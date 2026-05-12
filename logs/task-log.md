# 작업 로그 (Task Log)

> 목적: 날짜별 작업 내용, 완료 항목, 다음 할 일 기록
> 프로젝트: AutoCAD MCP

---

## 2026-05-13 (수)

### 오늘 한 일

| 시간 | 작업 | 상태 |
|---|---|---|
| 세션 시작 | AutoCAD MCP 사전 조사 (.NET 플러그인 방식 결정) | ✅ |
| - | 환경 확인 (Node.js ✅, AutoCAD 2024 ✅, VS ❌) | ✅ |
| - | 프로젝트 디렉토리 생성 (`C:/Users/19467/autocad-mcp/`) | ✅ |
| - | MCP 서버 Node.js 프로젝트 초기화 및 패키지 설치 | ✅ |
| - | `logger.ts` — 개발 로그 자동 기록 모듈 | ✅ |
| - | `ipc-client.ts` — Named Pipe 클라이언트 | ✅ |
| - | `basic-tools.ts` — 기본 6개 도구 | ✅ |
| - | `floorplan-tools.ts` — 평면도 특화 6개 도구 | ✅ |
| - | `index.ts` — MCP 서버 진입점, 12개 도구 등록 | ✅ |
| - | TypeScript 타입 체크 통과 | ✅ |
| - | `McpPlugin.cs` — C# 플러그인 진입점 | ✅ |
| - | `PipeServer.cs` — Named Pipe 비동기 서버 | ✅ |
| - | `ToolDispatcher.cs` — 12개 도구 AutoCAD 구현 | ✅ |
| - | `docs/README.md` — 설치 및 사용 가이드 | ✅ |
| - | 로그 분리 (dev-log / task-log) | ✅ |
| - | GitHub push (`1946735/cadAutoMcpv1`) | ✅ |

### 생성된 파일 (총 11개)

```
mcp-server/src/index.ts
mcp-server/src/logger.ts
mcp-server/src/ipc-client.ts
mcp-server/src/tools/basic-tools.ts
mcp-server/src/tools/floorplan-tools.ts
mcp-server/package.json
mcp-server/tsconfig.json
autocad-plugin/AutoCAD.McpPlugin.csproj
autocad-plugin/McpPlugin.cs
autocad-plugin/PipeServer.cs
autocad-plugin/ToolDispatcher.cs
docs/README.md
docs/claude-desktop-config.json
logs/dev-log.md
logs/task-log.md
```

### 다음 할 일

- [ ] Visual Studio 2022 Community 설치
- [ ] .NET SDK 8.0 설치
- [ ] C# 플러그인 빌드 (`Ctrl+Shift+B`)
- [ ] MCP 서버 빌드 (`npm run build`)
- [ ] AutoCAD에서 `NETLOAD` → DLL 선택 → `MCP_START`
- [ ] Claude Desktop config 적용 후 연결 테스트 (`ping_autocad`)
- [ ] 아파트 평면도 생성 테스트 (`create_apartment`)

---
