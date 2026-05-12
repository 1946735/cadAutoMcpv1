using System;
using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.ApplicationServices;

[assembly: ExtensionApplication(typeof(AutoCAD.McpPlugin.McpPlugin))]

namespace AutoCAD.McpPlugin
{
    public class McpPlugin : IExtensionApplication
    {
        private PipeServer? _pipeServer;

        public void Initialize()
        {
            try
            {
                var doc = Application.DocumentManager.MdiActiveDocument;
                doc?.Editor.WriteMessage("\n[AutoCAD MCP] 플러그인 로드 중...\n");

                _pipeServer = new PipeServer();
                _pipeServer.Start();

                doc?.Editor.WriteMessage("[AutoCAD MCP] ✅ Named Pipe 서버 시작됨 (\\\\.\\pipe\\autocad-mcp)\n");
                doc?.Editor.WriteMessage("[AutoCAD MCP] MCP_STOP 명령으로 서버를 중지할 수 있습니다.\n");
            }
            catch (System.Exception ex)
            {
                Application.DocumentManager.MdiActiveDocument?
                    .Editor.WriteMessage($"[AutoCAD MCP] ❌ 초기화 실패: {ex.Message}\n");
            }
        }

        public void Terminate()
        {
            _pipeServer?.Stop();
        }

        [CommandMethod("MCP_START")]
        public void StartServer()
        {
            var doc = Application.DocumentManager.MdiActiveDocument;
            if (_pipeServer?.IsRunning == true)
            {
                doc.Editor.WriteMessage("[AutoCAD MCP] 이미 실행 중입니다.\n");
                return;
            }
            _pipeServer ??= new PipeServer();
            _pipeServer.Start();
            doc.Editor.WriteMessage("[AutoCAD MCP] ✅ 서버 시작됨\n");
        }

        [CommandMethod("MCP_STOP")]
        public void StopServer()
        {
            _pipeServer?.Stop();
            Application.DocumentManager.MdiActiveDocument?
                .Editor.WriteMessage("[AutoCAD MCP] 서버 중지됨\n");
        }

        [CommandMethod("MCP_STATUS")]
        public void ShowStatus()
        {
            var doc = Application.DocumentManager.MdiActiveDocument;
            var status = _pipeServer?.IsRunning == true ? "✅ 실행 중" : "⛔ 중지됨";
            doc.Editor.WriteMessage($"[AutoCAD MCP] 상태: {status}\n");
            doc.Editor.WriteMessage($"[AutoCAD MCP] Pipe: \\\\.\\pipe\\autocad-mcp\n");
        }
    }
}
