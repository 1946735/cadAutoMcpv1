import * as net from "net";
import { appendLog } from "./logger";

const PIPE_NAME = "\\\\.\\pipe\\autocad-mcp";
const TIMEOUT_MS = 10000;

export interface IpcCommand {
  tool: string;
  params: Record<string, unknown>;
  requestId: string;
}

export interface IpcResponse {
  requestId: string;
  success: boolean;
  data?: unknown;
  error?: string;
}

export async function sendCommand(command: IpcCommand): Promise<IpcResponse> {
  return new Promise((resolve, reject) => {
    const client = net.createConnection(PIPE_NAME);
    let buffer = "";
    let settled = false;

    const timer = setTimeout(() => {
      if (!settled) {
        settled = true;
        client.destroy();
        const err = `IPC 타임아웃 (${TIMEOUT_MS}ms) — tool: ${command.tool}`;
        appendLog("IPC", err, "fail");
        reject(new Error(err));
      }
    }, TIMEOUT_MS);

    client.on("connect", () => {
      const payload = JSON.stringify(command) + "\n";
      client.write(payload, "utf-8");
    });

    client.on("data", (chunk) => {
      buffer += chunk.toString("utf-8");
      const newlineIdx = buffer.indexOf("\n");
      if (newlineIdx !== -1) {
        const line = buffer.slice(0, newlineIdx).trim();
        buffer = buffer.slice(newlineIdx + 1);
        if (!settled) {
          settled = true;
          clearTimeout(timer);
          client.end();
          try {
            const response: IpcResponse = JSON.parse(line);
            resolve(response);
          } catch {
            reject(new Error(`IPC 응답 파싱 실패: ${line}`));
          }
        }
      }
    });

    client.on("error", (err) => {
      if (!settled) {
        settled = true;
        clearTimeout(timer);
        appendLog("IPC", `Named Pipe 연결 오류: ${err.message}`, "fail");
        reject(new Error(`AutoCAD 플러그인에 연결할 수 없습니다. AutoCAD가 실행 중이고 MCP_START 명령을 실행했는지 확인하세요.\n원인: ${err.message}`));
      }
    });

    client.on("close", () => {
      clearTimeout(timer);
    });
  });
}

export async function pingAutoCAD(): Promise<boolean> {
  try {
    const response = await sendCommand({
      tool: "ping",
      params: {},
      requestId: `ping-${Date.now()}`,
    });
    return response.success;
  } catch {
    return false;
  }
}
