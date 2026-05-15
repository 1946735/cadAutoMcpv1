;; floorplan_tools.lsp
;; 평면도 전용 AutoLISP 도구 모음
;; 아파트 / 상가 평면도 자동화
;; cad-floor-mcp 프로젝트

;; ================================================================
;; 유틸리티 헬퍼
;; ================================================================

(defun fp-pt (x y) (list (float x) (float y) 0.0))

(defun fp-ensure-layer (name color ltype / lt)
  "도면층이 없으면 생성"
  (if (not (tblsearch "LAYER" name))
    (progn
      (command "_.LAYER" "_N" name "_C" (itoa color) name "_L" ltype name "")
    )
  )
  (command "_.LAYER" "_S" name "")
)

(defun fp-set-layer (name)
  (setvar "CLAYER" name)
)

;; ================================================================
;; 1. 도면 환경 설정 (평면도 표준 도면층 일괄 생성)
;; ================================================================
;; 사용법: (c:fp-setup-layers)
;; 도면층: 벽체(빨강), 창문(하늘), 문(초록), 치수(흰색), 텍스트(노랑), 가구(회색)

(defun c:fp-setup-layers ( / )
  "평면도 표준 도면층 생성"
  ;; name        color  linetype
  (fp-ensure-layer "벽체"   1  "Continuous")   ; 빨강
  (fp-ensure-layer "창문"   4  "Continuous")   ; 하늘
  (fp-ensure-layer "문"     3  "Continuous")   ; 초록
  (fp-ensure-layer "치수"   7  "Continuous")   ; 흰색
  (fp-ensure-layer "텍스트" 2  "Continuous")   ; 노랑
  (fp-ensure-layer "가구"   8  "Continuous")   ; 회색
  (fp-ensure-layer "중심선" 1  "CENTER")       ; 빨강 (중심선)
  (fp-ensure-layer "단열재" 5  "Continuous")   ; 파랑
  (fp-set-layer "벽체")
  (princ "\n[FP] 평면도 도면층 설정 완료.")
  (princ)
)

;; ================================================================
;; 2. 벽체 그리기 (두께 있는 벽)
;; ================================================================
;; 파라미터: x1 y1 x2 y2 thickness(기본 200mm)
;; 반환: "ok"

(defun c:fp-draw-wall (x1 y1 x2 y2 thickness / dx dy len nx ny
                        p1a p1b p2a p2b half)
  "두께 있는 벽체를 폴리선 2개로 그림"
  (setq half (/ (float thickness) 2.0))
  (setq dx (- (float x2) (float x1)))
  (setq dy (- (float y2) (float y1)))
  (setq len (sqrt (+ (* dx dx) (* dy dy))))
  (if (= len 0.0)
    (progn (princ "\n[FP] 오류: 시작점과 끝점이 같습니다.") (princ))
    (progn
      ;; 법선 벡터 (수직 방향)
      (setq nx (/ (* -1 dy) len))
      (setq ny (/ dx len))
      ;; 4개 꼭짓점
      (setq p1a (fp-pt (+ (float x1) (* nx half)) (+ (float y1) (* ny half))))
      (setq p1b (fp-pt (- (float x1) (* nx half)) (- (float y1) (* ny half))))
      (setq p2a (fp-pt (+ (float x2) (* nx half)) (+ (float y2) (* ny half))))
      (setq p2b (fp-pt (- (float x2) (* nx half)) (- (float y2) (* ny half))))
      ;; 벽체 레이어 설정 후 닫힌 폴리선 그리기
      (fp-ensure-layer "벽체" 1 "Continuous")
      (fp-set-layer "벽체")
      (command "_.PLINE" p1a p2a p2b p1b "_C")
      (princ "\n[FP] 벽체 그리기 완료.")
      (princ)
    )
  )
)

;; ================================================================
;; 3. 문 삽입 (단문 — 호 + 선)
;; ================================================================
;; 파라미터: x y width angle(0=우측으로 열림, 90=위로, 180=좌측, 270=아래)

(defun c:fp-insert-door (x y width angle / rad cx cy ex ey)
  "단문: 문틀선 + 열림 호(90도) 그리기"
  (setq rad (float width))
  (fp-ensure-layer "문" 3 "Continuous")
  (fp-set-layer "문")
  ;; 문틀 기준선 (현재 각도 방향)
  (setq cx (float x))
  (setq cy (float y))
  (setq ex (+ cx (* rad (cos (/ (* angle (atan 1.0)) 45.0)))))
  (setq ey (+ cy (* rad (sin (/ (* angle (atan 1.0)) 45.0)))))
  (command "_.LINE" (fp-pt cx cy) (fp-pt ex ey) "")
  ;; 열림 호 (90도 호, 시작각도=angle, 끝각도=angle+90)
  (command "_.ARC" "_C" (fp-pt cx cy)
           (fp-pt ex ey)
           "_A" "90")
  (princ "\n[FP] 문 삽입 완료.")
  (princ)
)

;; ================================================================
;; 4. 창문 삽입 (벽 위에 창문 기호)
;; ================================================================
;; 파라미터: x1 y1 x2 y2 (창문의 시작~끝 좌표)

(defun c:fp-insert-window (x1 y1 x2 y2 / mx my dx dy len nx ny
                             offset p1 p2 p3 p4 pm1 pm2)
  "창문 기호: 양쪽 선 + 중간 평행선 2개"
  (setq dx (- (float x2) (float x1)))
  (setq dy (- (float y2) (float y1)))
  (setq len (sqrt (+ (* dx dx) (* dy dy))))
  (if (= len 0.0)
    (princ "\n[FP] 오류: 창문 길이가 0입니다.")
    (progn
      (setq nx (/ (* -1 dy) len))
      (setq ny (/ dx len))
      (setq offset 50.0)   ; 창문 기호 폭 50mm
      (setq p1 (fp-pt (float x1) (float y1)))
      (setq p2 (fp-pt (float x2) (float y2)))
      (setq p3 (fp-pt (+ (float x1) (* nx offset)) (+ (float y1) (* ny offset))))
      (setq p4 (fp-pt (+ (float x2) (* nx offset)) (+ (float y2) (* ny offset))))
      (setq pm1 (fp-pt (+ (float x1) (* nx (/ offset 3.0)))
                       (+ (float y1) (* ny (/ offset 3.0)))))
      (setq pm2 (fp-pt (+ (float x2) (* nx (/ offset 3.0)))
                       (+ (float y2) (* ny (/ offset 3.0)))))
      (fp-ensure-layer "창문" 4 "Continuous")
      (fp-set-layer "창문")
      ;; 창문 외곽선
      (command "_.LINE" p1 p3 "")
      (command "_.LINE" p2 p4 "")
      ;; 유리 표시선 2개
      (command "_.LINE" p3 p4 "")
      (command "_.LINE" pm1 pm2 "")
      (princ "\n[FP] 창문 삽입 완료.")
      (princ)
    )
  )
)

;; ================================================================
;; 5. 방 이름 + 면적 텍스트
;; ================================================================
;; 파라미터: x y name area(㎡) height(텍스트 높이, 기본 300)

(defun c:fp-add-room-label (x y name area height / label)
  "방 이름과 면적을 도면에 표기"
  (fp-ensure-layer "텍스트" 2 "Continuous")
  (fp-set-layer "텍스트")
  (setq label (strcat name "\n" (rtos (float area) 2 2) "㎡"))
  (command "_.MTEXT"
           (fp-pt (float x) (float y))
           "_J" "_MC"
           "_H" (rtos (float height) 2 0)
           label
           "")
  (princ (strcat "\n[FP] 방 라벨 추가: " name))
  (princ)
)

;; ================================================================
;; 6. 자동 치수 (수평/수직)
;; ================================================================
;; 파라미터: x1 y1 x2 y2 offset(치수선 위치 거리) type("H"=수평/"V"=수직)

(defun c:fp-add-dimension (x1 y1 x2 y2 dim-offset dim-type / px py)
  "선형 치수 자동 입력"
  (fp-ensure-layer "치수" 7 "Continuous")
  (fp-set-layer "치수")
  (if (= (strcase dim-type) "H")
    (progn
      ;; 수평 치수: 치수선은 y + offset
      (setq py (+ (float y1) (float dim-offset)))
      (command "_.DIMLINEAR"
               (fp-pt (float x1) (float y1))
               (fp-pt (float x2) (float y2))
               (fp-pt (/ (+ (float x1) (float x2)) 2.0) py))
    )
    (progn
      ;; 수직 치수: 치수선은 x + offset
      (setq px (+ (float x1) (float dim-offset)))
      (command "_.DIMLINEAR"
               (fp-pt (float x1) (float y1))
               (fp-pt (float x2) (float y2))
               (fp-pt px (/ (+ (float y1) (float y2)) 2.0)))
    )
  )
  (princ "\n[FP] 치수 추가 완료.")
  (princ)
)

;; ================================================================
;; 7. 방 생성 (사각형 외곽선 + 레이블 한번에)
;; ================================================================
;; 파라미터: x y width height name

(defun c:fp-create-room (x y w h name / area)
  "방 외곽 + 이름 + 면적 한번에 생성"
  (setq area (/ (* (float w) (float h)) 1000000.0))  ; mm² → ㎡
  (fp-ensure-layer "벽체" 1 "Continuous")
  (fp-set-layer "벽체")
  (command "_.RECTANGLE"
           (fp-pt (float x) (float y))
           (fp-pt (+ (float x) (float w)) (+ (float y) (float h))))
  ;; 중앙에 레이블
  (c:fp-add-room-label
    (+ (float x) (/ (float w) 2.0))
    (+ (float y) (/ (float h) 2.0))
    name
    area
    300)
  (princ (strcat "\n[FP] 방 생성 완료: " name))
  (princ)
)

;; ================================================================
;; 8. 아파트 단위세대 기본 틀 (59㎡ 기준)
;; ================================================================

(defun c:fp-create-apartment-59 (ox oy / )
  "59㎡ 표준 아파트 평면 기본 틀 생성 (기준점 ox, oy)"
  (c:fp-setup-layers)
  ;; 전체 외곽벽 (8500 x 14000)
  (c:fp-draw-wall (+ ox 0) (+ oy 0) (+ ox 8500) (+ oy 0) 200)
  (c:fp-draw-wall (+ ox 8500) (+ oy 0) (+ ox 8500) (+ oy 14000) 200)
  (c:fp-draw-wall (+ ox 8500) (+ oy 14000) (+ ox 0) (+ oy 14000) 200)
  (c:fp-draw-wall (+ ox 0) (+ oy 14000) (+ ox 0) (+ oy 0) 200)
  ;; 내부 칸막이
  (c:fp-draw-wall (+ ox 0) (+ oy 5500) (+ ox 5000) (+ oy 5500) 150)
  (c:fp-draw-wall (+ ox 5000) (+ oy 0) (+ ox 5000) (+ oy 9000) 150)
  ;; 방 레이블
  (c:fp-add-room-label (+ ox 4250) (+ oy 9750) "거실" 21.25 400)
  (c:fp-add-room-label (+ ox 2500) (+ oy 2750) "안방" 13.75 350)
  (c:fp-add-room-label (+ ox 7000) (+ oy 2750) "방2" 9.5 350)
  (c:fp-add-room-label (+ ox 4250) (+ oy 200) "주방/식당" 8.5 300)
  (princ "\n[FP] 59㎡ 아파트 기본 틀 생성 완료.")
  (princ)
)

;; ================================================================
;; 9. 상가 단위 기본 틀
;; ================================================================

(defun c:fp-create-store (ox oy w h name / area)
  "상가 단위 생성 (외곽벽 + 출입구 + 레이블)"
  (setq area (/ (* (float w) (float h)) 1000000.0))
  (c:fp-setup-layers)
  ;; 외곽벽
  (c:fp-draw-wall (+ ox 0) (+ oy 0) (+ ox w) (+ oy 0) 200)
  (c:fp-draw-wall (+ ox w) (+ oy 0) (+ ox w) (+ oy h) 200)
  (c:fp-draw-wall (+ ox w) (+ oy h) (+ ox 0) (+ oy h) 200)
  (c:fp-draw-wall (+ ox 0) (+ oy h) (+ ox 0) (+ oy 0) 200)
  ;; 전면 출입구 (폭 1500 중앙)
  (c:fp-insert-door (+ ox (/ (float w) 2.0)) (+ oy 0) 900 90)
  ;; 레이블
  (c:fp-add-room-label
    (+ ox (/ (float w) 2.0))
    (+ oy (/ (float h) 2.0))
    name area 400)
  (princ (strcat "\n[FP] 상가 단위 생성 완료: " name))
  (princ)
)

(princ "\n[FP] floorplan_tools.lsp 로드 완료.")
(princ)
