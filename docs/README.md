# AutoCAD MCP — 사용 설명서

## 최초 설정

### 1. Visual Studio 2022 설치
https://visualstudio.microsoft.com/ko/downloads/
- 워크로드: **.NET 데스크톱 개발** 체크

### 2. C# 플러그인 빌드
```
Visual Studio에서 autocad-plugin/AutoCAD.McpPlugin.csproj 열기
→ 빌드 → 솔루션 빌드 (Ctrl+Shift+B)
→ bin/Release/net48/AutoCAD.McpPlugin.dll 생성됨
```

### 3. MCP 서버 빌드
```bash
cd mcp-server
npm install
npm run build
```

### 4. Claude Desktop 설정
`%APPDATA%\Claude\claude_desktop_config.json` 파일에 아래 내용 추가:
```json
{
  "mcpServers": {
    "autocad": {
      "command": "node",
      "args": ["C:/Users/19467/autocad-mcp/mcp-server/dist/index.js"]
    }
  }
}
```

---

## 매일 사용하는 방법

1. **AutoCAD 실행**
2. **명령줄에 입력:** `NETLOAD`
   → `autocad-plugin/bin/Release/net48/AutoCAD.McpPlugin.dll` 선택
3. **명령줄에 입력:** `MCP_START` (처음 한 번만)
4. **Claude Desktop 열기** → AutoCAD 도구 사용

---

## 사용 가능한 MCP 도구

| 도구 | 설명 |
|---|---|
| `ping_autocad` | 연결 확인 |
| `get_drawing_info` | 현재 도면 정보 |
| `draw_line` | 선 그리기 |
| `draw_rect` | 사각형 그리기 |
| `draw_wall` | 벽 그리기 (두께 포함) |
| `setup_layers` | 건축 표준 레이어 자동 생성 |
| `insert_door` | 문 삽입 (단문/쌍문/미서기) |
| `insert_window` | 창문 삽입 |
| `add_room_label` | 공간명 + 면적 표기 |
| `create_apartment` | 아파트 평면도 자동 생성 |
| `create_store` | 상가 평면도 자동 생성 |
| `add_dimension` | 치수선 삽입 |

---

## AutoCAD 플러그인 명령어

| 명령 | 기능 |
|---|---|
| `MCP_START` | Pipe 서버 시작 |
| `MCP_STOP` | Pipe 서버 중지 |
| `MCP_STATUS` | 서버 상태 확인 |
