import { z } from "zod";
import { sendCommand } from "../ipc-client";

// ─── 스키마 정의 ────────────────────────────────────────────

export const PingSchema = z.object({});

export const GetDrawingInfoSchema = z.object({});

export const DrawLineSchema = z.object({
  startX: z.number().describe("시작점 X 좌표 (mm)"),
  startY: z.number().describe("시작점 Y 좌표 (mm)"),
  endX: z.number().describe("끝점 X 좌표 (mm)"),
  endY: z.number().describe("끝점 Y 좌표 (mm)"),
  layer: z.string().optional().default("0").describe("레이어 이름"),
});

export const DrawRectSchema = z.object({
  x: z.number().describe("좌하단 X 좌표 (mm)"),
  y: z.number().describe("좌하단 Y 좌표 (mm)"),
  width: z.number().describe("가로 길이 (mm)"),
  height: z.number().describe("세로 길이 (mm)"),
  layer: z.string().optional().default("0").describe("레이어 이름"),
});

export const DrawWallSchema = z.object({
  startX: z.number().describe("시작점 X (mm)"),
  startY: z.number().describe("시작점 Y (mm)"),
  endX: z.number().describe("끝점 X (mm)"),
  endY: z.number().describe("끝점 Y (mm)"),
  thickness: z.number().optional().default(200).describe("벽 두께 (mm), 기본값 200"),
  layer: z.string().optional().default("A-WALL").describe("레이어 이름"),
});

export const SetupLayersSchema = z.object({});

// ─── 도구 핸들러 ────────────────────────────────────────────

export async function handlePing() {
  const res = await sendCommand({ tool: "ping", params: {}, requestId: `ping-${Date.now()}` });
  return res.success
    ? { content: [{ type: "text" as const, text: "✅ AutoCAD 연결 정상" }] }
    : { content: [{ type: "text" as const, text: "❌ AutoCAD 연결 실패" }], isError: true };
}

export async function handleGetDrawingInfo() {
  const res = await sendCommand({ tool: "get_drawing_info", params: {}, requestId: `info-${Date.now()}` });
  if (!res.success) throw new Error(res.error ?? "도면 정보 조회 실패");
  const info = res.data as Record<string, unknown>;
  const text = [
    `📐 현재 도면 정보`,
    `파일명: ${info.fileName ?? "없음"}`,
    `경로: ${info.filePath ?? "없음"}`,
    `레이어 수: ${info.layerCount ?? 0}`,
    `객체 수: ${info.entityCount ?? 0}`,
  ].join("\n");
  return { content: [{ type: "text" as const, text }] };
}

export async function handleDrawLine(params: z.infer<typeof DrawLineSchema>) {
  const res = await sendCommand({ tool: "draw_line", params, requestId: `line-${Date.now()}` });
  if (!res.success) throw new Error(res.error ?? "선 그리기 실패");
  return { content: [{ type: "text" as const, text: `✅ 선 그리기 완료\n(${params.startX},${params.startY}) → (${params.endX},${params.endY}) [레이어: ${params.layer}]` }] };
}

export async function handleDrawRect(params: z.infer<typeof DrawRectSchema>) {
  const res = await sendCommand({ tool: "draw_rect", params, requestId: `rect-${Date.now()}` });
  if (!res.success) throw new Error(res.error ?? "사각형 그리기 실패");
  return { content: [{ type: "text" as const, text: `✅ 사각형 그리기 완료\n위치: (${params.x},${params.y}) 크기: ${params.width}×${params.height}mm [레이어: ${params.layer}]` }] };
}

export async function handleDrawWall(params: z.infer<typeof DrawWallSchema>) {
  const res = await sendCommand({ tool: "draw_wall", params, requestId: `wall-${Date.now()}` });
  if (!res.success) throw new Error(res.error ?? "벽 그리기 실패");
  return { content: [{ type: "text" as const, text: `✅ 벽 그리기 완료\n(${params.startX},${params.startY}) → (${params.endX},${params.endY}) 두께: ${params.thickness}mm` }] };
}

export async function handleSetupLayers() {
  const res = await sendCommand({ tool: "setup_layers", params: {}, requestId: `layers-${Date.now()}` });
  if (!res.success) throw new Error(res.error ?? "레이어 설정 실패");
  return { content: [{ type: "text" as const, text: "✅ 건축 표준 레이어 생성 완료\nA-WALL, A-DOOR, A-WIND, A-ROOM, A-DIMS, A-TEXT, A-GRID" }] };
}
