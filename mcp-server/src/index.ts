import { McpServer } from "@modelcontextprotocol/sdk/server/mcp.js";
import { StdioServerTransport } from "@modelcontextprotocol/sdk/server/stdio.js";
import { appendLog, updatePhaseStatus } from "./logger";

import {
  PingSchema, GetDrawingInfoSchema, DrawLineSchema, DrawRectSchema, DrawWallSchema, SetupLayersSchema,
  handlePing, handleGetDrawingInfo, handleDrawLine, handleDrawRect, handleDrawWall, handleSetupLayers,
} from "./tools/basic-tools";

import {
  InsertDoorSchema, InsertWindowSchema, AddRoomLabelSchema,
  CreateApartmentSchema, CreateStoreSchema, AddDimensionSchema,
  handleInsertDoor, handleInsertWindow, handleAddRoomLabel,
  handleCreateApartment, handleCreateStore, handleAddDimension,
} from "./tools/floorplan-tools";

const server = new McpServer({
  name: "autocad-mcp",
  version: "1.0.0",
});

// ─── 기본 도구 ────────────────────────────────────────────────

server.tool("ping_autocad", "AutoCAD 연결 상태 확인", PingSchema.shape, async () => handlePing());

server.tool("get_drawing_info", "현재 열린 도면의 정보 조회 (파일명, 레이어 수, 객체 수)", GetDrawingInfoSchema.shape, async () => handleGetDrawingInfo());

server.tool("draw_line", "AutoCAD에 선을 그립니다", DrawLineSchema.shape, async (params) => handleDrawLine(params));

server.tool("draw_rect", "AutoCAD에 사각형을 그립니다", DrawRectSchema.shape, async (params) => handleDrawRect(params));

server.tool("draw_wall", "건축 도면용 벽을 그립니다. 지정한 두께로 두 줄의 평행선을 생성합니다", DrawWallSchema.shape, async (params) => handleDrawWall(params));

server.tool("setup_layers", "건축 평면도 표준 레이어를 자동 생성합니다 (A-WALL, A-DOOR, A-WIND, A-ROOM, A-DIMS, A-TEXT, A-GRID)", SetupLayersSchema.shape, async () => handleSetupLayers());

// ─── 평면도 특화 도구 ─────────────────────────────────────────

server.tool("insert_door", "평면도에 문을 삽입합니다 (단문/쌍문/미서기)", InsertDoorSchema.shape, async (params) => handleInsertDoor(params));

server.tool("insert_window", "평면도에 창문을 삽입합니다", InsertWindowSchema.shape, async (params) => handleInsertWindow(params));

server.tool("add_room_label", "공간에 이름과 면적을 텍스트로 표기합니다", AddRoomLabelSchema.shape, async (params) => handleAddRoomLabel(params));

server.tool("create_apartment", "아파트 평면도 초안을 자동으로 생성합니다. 전용면적과 구성을 입력하면 벽, 문, 창문, 공간명까지 한번에 생성합니다", CreateApartmentSchema.shape, async (params) => handleCreateApartment(params));

server.tool("create_store", "상가 평면도 초안을 자동으로 생성합니다. 폭과 깊이를 입력하면 벽, 문, 창고, 화장실을 포함한 평면을 생성합니다", CreateStoreSchema.shape, async (params) => handleCreateStore(params));

server.tool("add_dimension", "두 점 사이에 치수선을 삽입합니다", AddDimensionSchema.shape, async (params) => handleAddDimension(params));

// ─── 서버 시작 ────────────────────────────────────────────────

async function main() {
  appendLog("MCP Server", "서버 시작", "info");
  updatePhaseStatus("Phase 4", "✅ 완료");

  const transport = new StdioServerTransport();
  await server.connect(transport);

  appendLog("MCP Server", "stdio 전송 채널 연결 완료", "success");
}

main().catch((err) => {
  appendLog("MCP Server", `서버 시작 실패: ${err}`, "fail");
  process.exit(1);
});
