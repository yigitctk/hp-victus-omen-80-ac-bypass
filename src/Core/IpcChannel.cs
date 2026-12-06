using System;
using System.IO;
using System.IO.Pipes;
using System.Security;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;

namespace VictusBattery.Core
{
    public static class IpcChannel
    {
        public static IpcResponse SendRequest(
            IpcRequest request,
            int timeoutMs = 3000,
            string pipeName = ConfigAndStateStore.PipeName)
        {
            if (request == null)
            {
                IpcResponse badReq = new IpcResponse();
                badReq.Ok = false;
                badReq.Error = "IPC request cannot be null.";
                return badReq;
            }

            string targetPipe = string.IsNullOrEmpty(pipeName) ? ConfigAndStateStore.PipeName : pipeName;

            try
            {
                using (NamedPipeClientStream client = new NamedPipeClientStream(".", targetPipe, PipeDirection.InOut, PipeOptions.None))
                {
                    client.Connect(timeoutMs);

                    using (StreamWriter writer = new StreamWriter(client, new UTF8Encoding(false), 4096, true))
                    using (StreamReader reader = new StreamReader(client, Encoding.UTF8, true, 4096, true))
                    {
                        writer.AutoFlush = true;
                        string reqJson = ConfigAndStateStore.ToJson(request);
                        writer.WriteLine(reqJson);
                        writer.Flush();

                        string respLine = reader.ReadLine();
                        if (string.IsNullOrEmpty(respLine))
                        {
                            IpcResponse emptyResp = new IpcResponse();
                            emptyResp.Ok = false;
                            emptyResp.Error = "Empty response received from service pipe.";
                            return emptyResp;
                        }

                        IpcResponse parsed = ConfigAndStateStore.FromJson<IpcResponse>(respLine);
                        if (parsed == null)
                        {
                            IpcResponse nullResp = new IpcResponse();
                            nullResp.Ok = false;
                            nullResp.Error = "Failed to deserialize IPC response.";
                            return nullResp;
                        }
                        return parsed;
                    }
                }
            }
            catch (TimeoutException ex)
            {
                IpcResponse err = new IpcResponse();
                err.Ok = false;
                err.Error = "IPC connection timed out: " + ex.Message;
                return err;
            }
            catch (Exception ex)
            {
                IpcResponse err = new IpcResponse();
                err.Ok = false;
                err.Error = ex.Message;
                return err;
            }
        }
    }

    public sealed class IpcServer : IDisposable
    {
        private readonly string _pipeName;
        private readonly Func<IpcRequest, IpcResponse> _handler;
        private readonly Action<string> _logger;
        private readonly ManualResetEvent _stopEvent;
        private readonly object _lifecycleLock;

        private Thread _acceptThread;
        private volatile bool _running;
        private bool _disposed;

        public IpcServer(string pipeName, Func<IpcRequest, IpcResponse> handler, Action<string> logger)
        {
            if (handler == null)
            {
                throw new ArgumentNullException("handler");
            }
            _pipeName = string.IsNullOrEmpty(pipeName) ? ConfigAndStateStore.PipeName : pipeName;
            _handler = handler;
            _logger = logger;
            _stopEvent = new ManualResetEvent(false);
            _lifecycleLock = new object();
        }

        public void Start()
        {
            lock (_lifecycleLock)
            {
                if (_disposed)
                {
                    throw new ObjectDisposedException("IpcServer");
                }
                if (_running)
                {
                    return;
                }
                _stopEvent.Reset();
                _running = true;
                _acceptThread = new Thread(AcceptLoop);
                _acceptThread.IsBackground = true;
                _acceptThread.Name = "VictusIpcAcceptLoop";
                _acceptThread.Start();
            }
        }

        public void Stop()
        {
            Thread threadToJoin = null;
            lock (_lifecycleLock)
            {
                if (!_running)
                {
                    return;
                }
                _running = false;
                _stopEvent.Set();
                threadToJoin = _acceptThread;
                _acceptThread = null;
            }

            if (threadToJoin != null && threadToJoin.IsAlive)
            {
                threadToJoin.Join(2000);
            }
        }

        public void Dispose()
        {
            Stop();
            lock (_lifecycleLock)
            {
                if (!_disposed)
                {
                    _disposed = true;
                    _stopEvent.Close();
                }
            }
        }

        private void AcceptLoop()
        {
            while (_running)
            {
                NamedPipeServerStream server = null;
                try
                {
                    server = CreateServerStream();
                    IAsyncResult ar = server.BeginWaitForConnection(null, null);
                    int signaled = WaitHandle.WaitAny(new WaitHandle[] { _stopEvent, ar.AsyncWaitHandle });
                    if (signaled == 0 || !_running)
                    {
                        server.Dispose();
                        server = null;
                        break;
                    }

                    server.EndWaitForConnection(ar);
                    NamedPipeServerStream connectedPipe = server;
                    server = null;

                    ThreadPool.QueueUserWorkItem(HandleClientWorkItem, connectedPipe);
                }
                catch (Exception ex)
                {
                    if (server != null)
                    {
                        try
                        {
                            server.Dispose();
                        }
                        catch
                        {
                        }
                    }

                    if (_running)
                    {
                        Log("IPC accept loop error: " + ex.Message);
                        Thread.Sleep(250);
                    }
                }
            }
        }

        private void HandleClientWorkItem(object state)
        {
            NamedPipeServerStream pipe = state as NamedPipeServerStream;
            if (pipe == null)
            {
                return;
            }

            using (pipe)
            {
                try
                {
                    using (StreamReader reader = new StreamReader(pipe, Encoding.UTF8, true, 4096, true))
                    using (StreamWriter writer = new StreamWriter(pipe, new UTF8Encoding(false), 4096, true))
                    {
                        writer.AutoFlush = true;
                        string line = reader.ReadLine();
                        IpcResponse response;

                        if (string.IsNullOrEmpty(line))
                        {
                            response = new IpcResponse();
                            response.Ok = false;
                            response.Error = "Empty IPC request.";
                        }
                        else
                        {
                            try
                            {
                                IpcRequest request = ConfigAndStateStore.FromJson<IpcRequest>(line);
                                if (request == null)
                                {
                                    response = new IpcResponse();
                                    response.Ok = false;
                                    response.Error = "Invalid IPC request JSON.";
                                }
                                else
                                {
                                    response = _handler(request);
                                    if (response == null)
                                    {
                                        response = new IpcResponse();
                                        response.Ok = false;
                                        response.Error = "Handler returned null response.";
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                response = new IpcResponse();
                                response.Ok = false;
                                response.Error = ex.Message;
                            }
                        }

                        string respJson = ConfigAndStateStore.ToJson(response);
                        writer.WriteLine(respJson);
                        writer.Flush();

                        try
                        {
                            pipe.WaitForPipeDrain();
                        }
                        catch
                        {
                        }
                    }
                }
                catch (Exception ex)
                {
                    Log("IPC client handling error: " + ex.Message);
                }
            }
        }

        private NamedPipeServerStream CreateServerStream()
        {
            PipeSecurity fullSecurity = BuildFullPipeSecurity();
            if (fullSecurity != null)
            {
                try
                {
                    return new NamedPipeServerStream(
                        _pipeName,
                        PipeDirection.InOut,
                        NamedPipeServerStream.MaxAllowedServerInstances,
                        PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous,
                        4096,
                        4096,
                        fullSecurity);
                }
                catch (UnauthorizedAccessException)
                {
                }
                catch (SecurityException)
                {
                }
            }

            PipeSecurity fallbackSecurity = BuildFallbackPipeSecurity();
            if (fallbackSecurity != null)
            {
                try
                {
                    return new NamedPipeServerStream(
                        _pipeName,
                        PipeDirection.InOut,
                        NamedPipeServerStream.MaxAllowedServerInstances,
                        PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous,
                        4096,
                        4096,
                        fallbackSecurity);
                }
                catch (UnauthorizedAccessException)
                {
                }
                catch (SecurityException)
                {
                }
            }

            return new NamedPipeServerStream(
                _pipeName,
                PipeDirection.InOut,
                NamedPipeServerStream.MaxAllowedServerInstances,
                PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous,
                4096,
                4096);
        }

        private static PipeSecurity BuildFullPipeSecurity()
        {
            try
            {
                PipeSecurity ps = new PipeSecurity();
                ps.AddAccessRule(new PipeAccessRule(
                    new SecurityIdentifier(WellKnownSidType.NetworkSid, null),
                    PipeAccessRights.FullControl,
                    AccessControlType.Deny));
                ps.AddAccessRule(new PipeAccessRule(
                    new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
                    PipeAccessRights.FullControl,
                    AccessControlType.Allow));
                ps.AddAccessRule(new PipeAccessRule(
                    new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
                    PipeAccessRights.FullControl,
                    AccessControlType.Allow));

                WindowsIdentity current = WindowsIdentity.GetCurrent();
                if (current != null && current.User != null)
                {
                    ps.AddAccessRule(new PipeAccessRule(
                        current.User,
                        PipeAccessRights.FullControl,
                        AccessControlType.Allow));
                }

                ps.AddAccessRule(new PipeAccessRule(
                    new SecurityIdentifier(WellKnownSidType.AuthenticatedUserSid, null),
                    PipeAccessRights.ReadWrite,
                    AccessControlType.Allow));
                return ps;
            }
            catch
            {
                return null;
            }
        }

        private static PipeSecurity BuildFallbackPipeSecurity()
        {
            try
            {
                PipeSecurity ps = new PipeSecurity();
                WindowsIdentity current = WindowsIdentity.GetCurrent();
                if (current != null && current.User != null)
                {
                    ps.AddAccessRule(new PipeAccessRule(
                        current.User,
                        PipeAccessRights.FullControl,
                        AccessControlType.Allow));
                }
                ps.AddAccessRule(new PipeAccessRule(
                    new SecurityIdentifier(WellKnownSidType.AuthenticatedUserSid, null),
                    PipeAccessRights.ReadWrite,
                    AccessControlType.Allow));
                return ps;
            }
            catch
            {
                return null;
            }
        }

        private void Log(string msg)
        {
            if (_logger != null)
            {
                try
                {
                    _logger(msg);
                }
                catch
                {
                }
            }
        }
    }
}
