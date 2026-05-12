# 개발 로그 (Development Log)

> 목적: 기술적 결정, 아키텍처, 환경 정보, 에러 및 해결 방법 기록
> 프로젝트: AutoCAD MCP — .NET 플러그인 + Node.js MCP 서버
> 시작일: 2026-05-13
> AI 보조: Claude (Sonnet 4.6)

---

## 환경 정보

| 항목 | 값 |
|---|---|
| OS | Windows 10 Home 10.0.19045 |
| AutoCAD | 2024 한국어 (24.3.61.0) |
| Node.js | v24.15.0 |
| .NET SDK | ⏳ 설치 필요 |
| Visual Studio | ⏳ 설치 필요 |

---

## 아키텍처 결정

```
Claude (AI)
    ↕  MCP 프로토콜 (stdio)
MCP Server  [mcp-server/]  — Node.js + TypeScript
    ↕  Named Pipe (\\.\\pipe\\autocad-mcp)
AutoCAD Plugin  [autocad-plugin/]  — C# .NET Framework 4.8
    ↕  AutoCAD .NET API (ObjectARX)
AutoCAD 2024
```

### 선택 이유
- **Named Pipe IPC**: 로컬 전용, 빠름, Windows 네이티브 — COM/HTTP 대비 안정적
- **.NET Framework 4.8**: AutoCAD 2024가 요구하는 런타임
- **TypeScript MCP SDK**: 공식 `@modelcontextprotocol/sdk` 사용, 타입 안정성 확보

---

## 개발 Phase 진행 현황

| Phase | 내용 | 상태 |
|---|---|---|
| Phase 1 | 프로젝트 구조 & 로그 시스템 | ✅ 완료 |
| Phase 2 | C# AutoCAD 플러그인 뼈대 | ✅ 완료 |
| Phase 3 | Named Pipe IPC 통신 | ✅ 완료 |
| Phase 4 | MCP 서버 (Node.js) 구축 | ✅ 완료 |
| Phase 5 | 평면도 특화 도구 개발 | ✅ 완료 |
| Phase 6 | 통합 테스트 | ⏳ Visual Studio 설치 후 진행 |

---

## 상세 기록

### [2026-05-13] Phase 1 — 프로젝트 초기화

**환경 확인 결과:**
- Node.js v24.15.0 ✅
- AutoCAD 2024 한국어 ✅
- .NET SDK / Visual Studio ❌ → 설치 필요

**디렉토리 구조 확정:**
```
autocad-mcp/
├── mcp-server/       Node.js + TypeScript MCP 서버
├── autocad-plugin/   C# .NET AutoCAD 플러그인
├── logs/             dev-log.md + task-log.md
└── docs/             README, Claude Desktop 설정
```

---

### [2026-05-13] Phase 2~3 — C# 플러그인 + IPC

**핵심 구현:**
- `IExtensionApplication` → `Initialize()` 에서 PipeServer 자동 시작
- `NamedPipeServerStream` 비동기 루프 — 다중 클라이언트 순차 처리
- JSON 프로토콜: `{ tool, params, requestId }` → `{ requestId, success, data, error }`
- AutoCAD 커맨드: `MCP_START`, `MCP_STOP`, `MCP_STATUS`

**NuGet 패키지:**
- `AutoCAD.NET` v24.0.0 (AutoCAD 2024 대응)
- `Newtonsoft.Json` v13.0.3

---

### [2026-05-13] Phase 4 — MCP 서버

**npm 패키지:**
- `@modelcontextprotocol/sdk` ^1.29.0
- `zod` ^4.4.3
- TypeScript 타입 체크 통과 ✅

---

### [2026-05-13] Phase 5 — 평면도 특화 도구

**등록된 12개 도구:**

| 도구 | 분류 |
|---|---|
| `ping_autocad` | 기본 |
| `get_drawing_info` | 기본 |
| `draw_line` | 기본 |
| `draw_rect` | 기본 |
| `draw_wall` | 건축 |
| `setup_layers` | 건축 |
| `insert_door` | 건축 요소 |
| `insert_window` | 건축 요소 |
| `add_room_label` | 텍스트 |
| `create_apartment` | 자동 생성 |
| `create_store` | 자동 생성 |
| `add_dimension` | 치수 |

**건축 표준 레이어:**
`A-WALL`(흰), `A-DOOR`(청록), `A-WIND`(파랑), `A-ROOM`(초록), `A-DIMS`(노랑), `A-TEXT`(빨강), `A-GRID`(회색)

---

## 에러 및 해결 기록

### [2026-05-13] TypeScript 컴파일 오류
- **문제**: `types: ["node"]` 누락으로 `fs`, `net`, `process` 인식 불가
- **해결**: `tsconfig.json`에 `"types": ["node"]` 추가 → ✅ 해결

---
