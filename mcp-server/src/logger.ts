import * as fs from "fs";
import * as path from "path";

const LOG_FILE = path.resolve(__dirname, "../../logs/dev-log.md");

type LogLevel = "success" | "fail" | "warn" | "info";

const ICONS: Record<LogLevel, string> = {
  success: "✅",
  fail: "❌",
  warn: "⚠️",
  info: "📝",
};

export function appendLog(phase: string, message: string, level: LogLevel = "info", detail?: string): void {
  const timestamp = new Date().toLocaleString("ko-KR", {
    timeZone: "Asia/Seoul",
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
    second: "2-digit",
    hour12: false,
  });

  const icon = ICONS[level];
  const detailBlock = detail ? `\n**상세:**\n\`\`\`\n${detail}\n\`\`\`` : "";

  const entry = `
### [${timestamp}] ${phase}

**작업 내용:** ${message}

**결과:** ${icon} ${level}${detailBlock}

---
`;

  try {
    fs.appendFileSync(LOG_FILE, entry, "utf-8");
    console.error(`[LOG] ${phase} — ${message} ${icon}`);
  } catch (err) {
    console.error(`[LOG ERROR] 로그 파일 쓰기 실패: ${err}`);
  }
}

export function updatePhaseStatus(phase: string, status: "🔄 진행 중" | "✅ 완료" | "❌ 실패" | "⏳ 대기"): void {
  try {
    let content = fs.readFileSync(LOG_FILE, "utf-8");
    const regex = new RegExp(`(\\| ${phase}[^|]*\\|[^|]*\\|)[^|]*(\\|)`, "g");
    content = content.replace(regex, `$1 ${status} $2`);
    fs.writeFileSync(LOG_FILE, content, "utf-8");
  } catch (err) {
    console.error(`[LOG ERROR] Phase 상태 업데이트 실패: ${err}`);
  }
}
