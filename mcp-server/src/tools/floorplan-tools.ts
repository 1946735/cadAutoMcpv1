import { z } from "zod";
import { sendCommand } from "../ipc-client";

// ─── 스키마 정의 ────────────────────────────────────────────

export const InsertDoorSchema = z.object({
  x: z.number().describe("문 중심 X 좌표 (mm)"),
  y: z.number().describe("문 중심 Y 좌표 (mm)"),
  width: z.number().optional().default(900).describe("문 너비 (mm), 기본값 900"),
  angle: z.number().optional().default(0).describe("회전 각도 (도)"),
  type: z.enum(["single", "double", "sliding"]).optional().default("single").describe("문 종류: single(단문), double(쌍문), sliding(미서기)"),
  layer: z.string().optional().default("A-DOOR"),
});

export const InsertWindowSchema = z.object({
  x: z.number().describe("창문 중심 X 좌표 (mm)"),
  y: z.number().describe("창문 중심 Y 좌표 (mm)"),
  width: z.number().optional().default(1200).describe("창문 너비 (mm), 기본값 1200"),
  angle: z.number().optional().default(0).describe("회전 각도 (도)"),
  layer: z.string().optional().default("A-WIND"),
});

export const AddRoomLabelSchema = z.object({
  x: z.number().describe("텍스트 X 좌표 (mm)"),
  y: z.number().describe("텍스트 Y 좌표 (mm)"),
  name: z.string().describe("공간 이름 (예: 거실, 주방, 침실1)"),
  area: z.number().optional().describe("면적 (m²), 선택사항"),
  height: z.number().optional().default(250).describe("텍스트 높이 (mm)"),
  layer: z.string().optional().default("A-TEXT"),
});

export const CreateApartmentSchema = z.object({
  originX: z.number().optional().default(0).describe("시작 X 좌표 (mm)"),
  originY: z.number().optional().default(0).describe("시작 Y 좌표 (mm)"),
  totalArea: z.number().describe("전용면적 (m²), 예: 59, 84, 114"),
  type: z.enum(["2bay", "3bay", "4bay"]).optional().default("3bay").describe("베이 구성"),
  rooms: z.number().optional().default(3).describe("침실 수"),
  bathrooms: z.number().optional().default(2).describe("화장실 수"),
});

export const CreateStoreSchema = z.object({
  originX: z.number().optional().default(0).describe("시작 X 좌표 (mm)"),
  originY: z.number().optional().default(0).describe("시작 Y 좌표 (mm)"),
  width: z.number().describe("가게 폭 (mm)"),
  depth: z.number().describe("가게 깊이 (mm)"),
  hasBackRoom: z.boolean().optional().default(true).describe("창고/후실 포함 여부"),
  hasBathroom: z.boolean().optional().default(true).describe("화장실 포함 여부"),
});

export const AddDimensionSchema = z.object({
  x1: z.number().describe("시작점 X (mm)"),
  y1: z.number().describe("시작점 Y (mm)"),
  x2: z.number().describe("끝점 X (mm)"),
  y2: z.number().describe("끝점 Y (mm)"),
  offset: z.number().optional().default(500).describe("치수선 오프셋 (mm)"),
  layer: z.string().optional().default("A-DIMS"),
});

// ─── 도구 핸들러 ────────────────────────────────────────────

export async function handleInsertDoor(params: z.infer<typeof InsertDoorSchema>) {
  const res = await sendCommand({ tool: "insert_door", params, requestId: `door-${Date.now()}` });
  if (!res.success) throw new Error(res.error ?? "문 삽입 실패");
  const typeLabel = { single: "단문", double: "쌍문", sliding: "미서기" }[params.type ?? "single"];
  return { content: [{ type: "text" as const, text: `✅ ${typeLabel} 삽입 완료\n위치: (${params.x},${params.y}) 너비: ${params.width}mm` }] };
}

export async function handleInsertWindow(params: z.infer<typeof InsertWindowSchema>) {
  const res = await sendCommand({ tool: "insert_window", params, requestId: `wind-${Date.now()}` });
  if (!res.success) throw new Error(res.error ?? "창문 삽입 실패");
  return { content: [{ type: "text" as const, text: `✅ 창문 삽입 완료\n위치: (${params.x},${params.y}) 너비: ${params.width}mm` }] };
}

export async function handleAddRoomLabel(params: z.infer<typeof AddRoomLabelSchema>) {
  const res = await sendCommand({ tool: "add_room_label", params, requestId: `label-${Date.now()}` });
  if (!res.success) throw new Error(res.error ?? "공간명 삽입 실패");
  const areaText = params.area ? ` (${params.area}m²)` : "";
  return { content: [{ type: "text" as const, text: `✅ 공간명 삽입: ${params.name}${areaText}` }] };
}

export async function handleCreateApartment(params: z.infer<typeof CreateApartmentSchema>) {
  const res = await sendCommand({ tool: "create_apartment", params, requestId: `apt-${Date.now()}` });
  if (!res.success) throw new Error(res.error ?? "아파트 평면 생성 실패");
  return {
    content: [{
      type: "text" as const,
      text: [
        `✅ 아파트 평면도 생성 완료`,
        `전용면적: ${params.totalArea}m²`,
        `구성: ${params.type}, 침실 ${params.rooms}개, 화장실 ${params.bathrooms}개`,
        `시작점: (${params.originX}, ${params.originY})`,
      ].join("\n"),
    }],
  };
}

export async function handleCreateStore(params: z.infer<typeof CreateStoreSchema>) {
  const res = await sendCommand({ tool: "create_store", params, requestId: `store-${Date.now()}` });
  if (!res.success) throw new Error(res.error ?? "상가 평면 생성 실패");
  const areaM2 = ((params.width * params.depth) / 1_000_000).toFixed(1);
  return {
    content: [{
      type: "text" as const,
      text: [
        `✅ 상가 평면도 생성 완료`,
        `크기: ${params.width}×${params.depth}mm (약 ${areaM2}m²)`,
        `창고: ${params.hasBackRoom ? "포함" : "없음"}, 화장실: ${params.hasBathroom ? "포함" : "없음"}`,
      ].join("\n"),
    }],
  };
}

export async function handleAddDimension(params: z.infer<typeof AddDimensionSchema>) {
  const res = await sendCommand({ tool: "add_dimension", params, requestId: `dim-${Date.now()}` });
  if (!res.success) throw new Error(res.error ?? "치수선 삽입 실패");
  const dist = Math.round(Math.sqrt((params.x2 - params.x1) ** 2 + (params.y2 - params.y1) ** 2));
  return { content: [{ type: "text" as const, text: `✅ 치수선 삽입 완료 (${dist}mm)` }] };
}
