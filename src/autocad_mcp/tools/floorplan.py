"""floorplan.py — 평면도 전용 MCP 도구 정의.

아파트 / 상가 등 주거·생활공간 평면도 자동화 도구 모음.
내부적으로 execute_lisp 또는 file_ipc._dispatch 를 통해
floorplan_tools.lsp 의 함수를 호출합니다.
"""

from __future__ import annotations

from typing import Any


def _lisp_call(func: str, *args: Any) -> str:
    """AutoLISP 함수 호출 문자열 생성.

    예: _lisp_call("c:fp-draw-wall", 0, 0, 5000, 0, 200)
    → "(c:fp-draw-wall 0.0 0.0 5000.0 0.0 200.0)"
    """
    parts = []
    for a in args:
        if isinstance(a, str):
            parts.append(f'"{a}"')
        elif isinstance(a, bool):
            parts.append("T" if a else "nil")
        else:
            parts.append(str(float(a)))
    return f"({func} {' '.join(parts)})"


# ================================================================
# 평면도 도구 함수들 (server.py 에서 MCP 도구로 등록)
# ================================================================

def build_setup_layers_lisp() -> str:
    """표준 평면도 도면층 일괄 생성."""
    return "(c:fp-setup-layers)"


def build_draw_wall_lisp(
    x1: float, y1: float,
    x2: float, y2: float,
    thickness: float = 200.0,
) -> str:
    """두께 있는 벽체 그리기.

    Args:
        x1, y1: 시작점 (mm)
        x2, y2: 끝점 (mm)
        thickness: 벽 두께 (mm, 기본 200)
    """
    return _lisp_call("c:fp-draw-wall", x1, y1, x2, y2, thickness)


def build_insert_door_lisp(
    x: float, y: float,
    width: float = 900.0,
    angle: float = 0.0,
) -> str:
    """단문 삽입.

    Args:
        x, y: 경첩(힌지) 위치 (mm)
        width: 문폭 (mm, 기본 900)
        angle: 열리는 방향 (도, 0=우측, 90=위, 180=좌측, 270=아래)
    """
    return _lisp_call("c:fp-insert-door", x, y, width, angle)


def build_insert_window_lisp(
    x1: float, y1: float,
    x2: float, y2: float,
) -> str:
    """창문 삽입.

    Args:
        x1, y1: 창문 시작점 (mm)
        x2, y2: 창문 끝점 (mm)
    """
    return _lisp_call("c:fp-insert-window", x1, y1, x2, y2)


def build_add_room_label_lisp(
    x: float, y: float,
    name: str,
    area: float,
    height: float = 300.0,
) -> str:
    """방 이름 + 면적 텍스트 추가.

    Args:
        x, y: 텍스트 중심 위치 (mm)
        name: 방 이름 (예: "거실", "안방")
        area: 면적 (㎡)
        height: 글자 높이 (mm, 기본 300)
    """
    return _lisp_call("c:fp-add-room-label", x, y, name, area, height)


def build_create_room_lisp(
    x: float, y: float,
    width: float, height: float,
    name: str,
) -> str:
    """방 생성 (외곽선 + 이름 + 면적 한번에).

    Args:
        x, y: 방의 좌하단 기준점 (mm)
        width: 방 가로 (mm)
        height: 방 세로 (mm)
        name: 방 이름
    """
    return _lisp_call("c:fp-create-room", x, y, width, height, name)


def build_add_dimension_lisp(
    x1: float, y1: float,
    x2: float, y2: float,
    offset: float = 500.0,
    dim_type: str = "H",
) -> str:
    """치수선 추가.

    Args:
        x1, y1: 치수 시작점 (mm)
        x2, y2: 치수 끝점 (mm)
        offset: 치수선 위치 거리 (mm, 기본 500)
        dim_type: "H"=수평, "V"=수직
    """
    return _lisp_call("c:fp-add-dimension", x1, y1, x2, y2, offset, dim_type)


def build_create_apartment_lisp(
    ox: float = 0.0,
    oy: float = 0.0,
    unit_type: str = "59",
) -> str:
    """아파트 단위세대 기본 틀 생성.

    Args:
        ox, oy: 기준점 (mm)
        unit_type: "59" (59㎡) 현재 지원
    """
    if unit_type == "59":
        return _lisp_call("c:fp-create-apartment-59", ox, oy)
    # 향후 다른 면적 타입 추가 가능
    return _lisp_call("c:fp-create-apartment-59", ox, oy)


def build_create_store_lisp(
    ox: float, oy: float,
    width: float, depth: float,
    name: str = "상가",
) -> str:
    """상가 단위 생성.

    Args:
        ox, oy: 기준점 (mm)
        width: 가로 (mm)
        depth: 세로/깊이 (mm)
        name: 상가 이름
    """
    return _lisp_call("c:fp-create-store", ox, oy, width, depth, name)
