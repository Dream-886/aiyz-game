using System;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SweetOnline {
    /// <summary>轻量 WebSocket 客户端。网络线程只收发文本，Unity 主线程在 Update 消费消息。</summary>
    public sealed class SweetWebSocket : IDisposable {
        readonly ConcurrentQueue<string> incoming = new ConcurrentQueue<string>();
        ClientWebSocket socket;
        CancellationTokenSource cancel;
        Thread receiveThread;
        public bool IsOpen { get { return socket != null && socket.State == WebSocketState.Open; } }
        public string LastError { get; set; }

        public bool Connect(string uri, int timeoutMs = 10000) {
            try {
                socket = new ClientWebSocket();
                cancel = new CancellationTokenSource();
                var task = socket.ConnectAsync(new Uri(uri), cancel.Token);
                if (!task.Wait(timeoutMs)) { LastError = "连接超时"; Dispose(); return false; }
                if (task.IsFaulted) { LastError = task.Exception != null ? task.Exception.GetBaseException().Message : "连接失败"; Dispose(); return false; }
                receiveThread = new Thread(ReceiveLoop) { IsBackground = true };
                receiveThread.Start();
                return true;
            } catch (Exception e) { LastError = e.Message; Dispose(); return false; }
        }

        public bool Send(string text) {
            if (!IsOpen) return false;
            try {
                byte[] bytes = Encoding.UTF8.GetBytes(text);
                socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cancel.Token).Wait(5000);
                return true;
            } catch (Exception e) { LastError = e.Message; return false; }
        }

        public bool TryDequeue(out string text) { return incoming.TryDequeue(out text); }

        void ReceiveLoop() {
            byte[] buffer = new byte[8192];
            try {
                while (IsOpen && !cancel.IsCancellationRequested) {
                    var builder = new StringBuilder();
                    WebSocketReceiveResult result;
                    do {
                        result = socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancel.Token).Result;
                        if (result.MessageType == WebSocketMessageType.Close) return;
                        builder.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
                    } while (!result.EndOfMessage);
                    incoming.Enqueue(builder.ToString());
                }
            } catch (Exception e) { if (!cancel.IsCancellationRequested) LastError = e.Message; }
        }

        public void Dispose() {
            try { if (cancel != null) cancel.Cancel(); } catch { }
            try { if (socket != null && socket.State == WebSocketState.Open) socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None).Wait(500); } catch { }
            try { if (socket != null) socket.Dispose(); } catch { }
            socket = null;
            if (cancel != null) cancel.Dispose();
            cancel = null;
        }
    }
}
