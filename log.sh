#!/bin/bash
# 개발 로그 추가 스크립트
# 사용법: ./log.sh "Phase 번호" "작업 내용" "결과(success/fail/info)"

PHASE="$1"
MESSAGE="$2"
STATUS="$3"
TIMESTAMP=$(date "+%Y-%m-%d %H:%M:%S")
LOG_FILE="$(dirname "$0")/logs/dev-log.md"

case "$STATUS" in
  success) ICON="✅" ;;
  fail)    ICON="❌" ;;
  warn)    ICON="⚠️" ;;
  *)       ICON="📝" ;;
esac

cat >> "$LOG_FILE" << EOF

### [$TIMESTAMP] $PHASE

**작업 내용:** $MESSAGE

**결과:** $ICON $STATUS

---
EOF

echo "[$TIMESTAMP] 로그 추가됨: $MESSAGE"
