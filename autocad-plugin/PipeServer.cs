using System;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using System.Threading.Tasks;
using Autodesk.AutoCAD.ApplicationServices;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AutoCAD.McpPlugin
{
    public class PipeServer
    {
        private const string PipeName = "autocad-mcp";
        private CancellationTokenSource? _cts;
        private readonly ToolDispatcher _dispatcher;

        public bool IsRunning { get; private set; }

        public PipeServer()
        {
            _dispatcher = new ToolDispatcher();
        }

        public void Start()
        {
            if (IsRunning) return;
            _cts = new CancellationTokenSource();
            IsRunning = true;
            Task.Run(() => ListenLoop(_cts.Token));
        }

        public void Stop()
        {
            _cts?.Cancel();
            IsRunning = false;
        }

        private async Task ListenLoop(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    using var pipe = new NamedPipeServerStream(
                        PipeName,
                        PipeDirection.InOut,
                        NamedPipeServerStream.MaxAllowedServerInstances,
                        PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous);

                    await pipe.WaitForConnectionAsync(ct);

                    _ = Task.Run(() => HandleClient(pipe), ct);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (System.Exception ex)
                {
                    LogToEditor($"[MCP Pipe] 오류: {ex.Message}");
                    await Task.Delay(1000, ct);
                }
            }
        }

        private async Task HandleClient(NamedPipeServerStream pipe)
        {
            try
            {
                using var reader = new StreamReader(pipe);
                using var writer = new StreamWriter(pipe) { AutoFlush = true };

                var line = await reader.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(line)) return;

                var request = JObject.Parse(line);
                var tool = request["tool"]?.ToString() ?? "";
                var requestId = request["requestId"]?.ToString() ?? "";
                var paramsObj = request["params"] as JObject ?? new JObject();

                IpcResponse response;
                try
                {
                    var result = await Application.DocumentManager.MdiActiveDocument
                        .GetAcadDocument()
                        .RunAsync(() => _dispatcher.Dispatch(tool, paramsObj));

                    response = new IpcResponse
                    {
                        RequestId = requestId,
                        Success = true,
                        Data = result,
                    };
                }
                catch (System.Exception ex)
                {
                    response = new IpcResponse
                    {
                        RequestId = requestId,
                        Success = false,
                        Error = ex.Message,
                    };
                }

                var json = JsonConvert.SerializeObject(response);
                await writer.WriteLineAsync(json);
            }
            catch (System.Exception ex)
            {
                LogToEditor($"[MCP Client] 처리 오류: {ex.Message}");
            }
        }

        private static void LogToEditor(string message)
        {
            try
            {
                Application.DocumentManager.MdiActiveDocument?
                    .Editor.WriteMessage(message + "\n");
            }
            catch { /* 도큐먼트 없을 때 무시 */ }
        }
    }

    public class IpcResponse
    {
        [JsonProperty("requestId")]
        public string RequestId { get; set; } = "";

        [JsonProperty("success")]
        public bool Success { get; set; }

        [JsonProperty("data")]
        public object? Data { get; set; }

        [JsonProperty("error")]
        public string? Error { get; set; }
    }
}
