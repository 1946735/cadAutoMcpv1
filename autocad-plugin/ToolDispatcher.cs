using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using Newtonsoft.Json.Linq;

namespace AutoCAD.McpPlugin
{
    public class ToolDispatcher
    {
        public object Dispatch(string tool, JObject p)
        {
            return tool switch
            {
                "ping"             => Ping(),
                "get_drawing_info" => GetDrawingInfo(),
                "draw_line"        => DrawLine(p),
                "draw_rect"        => DrawRect(p),
                "draw_wall"        => DrawWall(p),
                "setup_layers"     => SetupLayers(),
                "insert_door"      => InsertDoor(p),
                "insert_window"    => InsertWindow(p),
                "add_room_label"   => AddRoomLabel(p),
                "create_apartment" => CreateApartment(p),
                "create_store"     => CreateStore(p),
                "add_dimension"    => AddDimension(p),
                _                  => throw new ArgumentException($"알 수 없는 도구: {tool}"),
            };
        }

        // ─── 유틸 헬퍼 ────────────────────────────────────────

        private static Document Doc => Application.DocumentManager.MdiActiveDocument;
        private static Database Db  => Doc.Database;

        private static double D(JObject p, string key, double def = 0)
            => p[key]?.Value<double>() ?? def;
        private static string S(JObject p, string key, string def = "0")
            => p[key]?.Value<string>() ?? def;
        private static bool   B(JObject p, string key, bool def = true)
            => p[key]?.Value<bool>() ?? def;

        private static ObjectId AddEntity(Entity entity, string layerName)
        {
            using var tr = Db.TransactionManager.StartTransaction();
            var bt = (BlockTable)tr.GetObject(Db.BlockTableId, OpenMode.ForRead);
            var ms = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);
            EnsureLayer(tr, layerName);
            entity.Layer = layerName;
            ms.AppendEntity(entity);
            tr.AddNewlyCreatedDBObject(entity, true);
            tr.Commit();
            return entity.ObjectId;
        }

        private static void EnsureLayer(Transaction tr, string name)
        {
            var lt = (LayerTable)tr.GetObject(Db.LayerTableId, OpenMode.ForRead);
            if (lt.Has(name)) return;
            lt.UpgradeOpen();
            var layer = new LayerTableRecord { Name = name };
            lt.Add(layer);
            tr.AddNewlyCreatedDBObject(layer, true);
        }

        // ─── 기본 도구 구현 ───────────────────────────────────

        private static object Ping() => new { status = "ok", version = "1.0.0" };

        private static object GetDrawingInfo()
        {
            using var tr = Db.TransactionManager.StartTransaction();
            var lt = (LayerTable)tr.GetObject(Db.LayerTableId, OpenMode.ForRead);
            int layerCount = 0;
            foreach (var _ in lt) layerCount++;
            tr.Commit();
            return new
            {
                fileName   = System.IO.Path.GetFileName(Db.Filename),
                filePath   = Db.Filename,
                layerCount,
                entityCount = Db.ApproxNumObjects,
            };
        }

        private static object DrawLine(JObject p)
        {
            var line = new Line(
                new Point3d(D(p, "startX"), D(p, "startY"), 0),
                new Point3d(D(p, "endX"),   D(p, "endY"),   0));
            AddEntity(line, S(p, "layer", "0"));
            return new { drawn = "line" };
        }

        private static object DrawRect(JObject p)
        {
            double x = D(p, "x"), y = D(p, "y");
            double w = D(p, "width"), h = D(p, "height");
            string layer = S(p, "layer", "0");

            var poly = new Polyline();
            poly.AddVertexAt(0, new Point2d(x,     y),     0, 0, 0);
            poly.AddVertexAt(1, new Point2d(x + w, y),     0, 0, 0);
            poly.AddVertexAt(2, new Point2d(x + w, y + h), 0, 0, 0);
            poly.AddVertexAt(3, new Point2d(x,     y + h), 0, 0, 0);
            poly.Closed = true;
            AddEntity(poly, layer);
            return new { drawn = "rect" };
        }

        private static object DrawWall(JObject p)
        {
            double sx = D(p, "startX"), sy = D(p, "startY");
            double ex = D(p, "endX"),   ey = D(p, "endY");
            double t  = D(p, "thickness", 200) / 2.0;
            string layer = S(p, "layer", "A-WALL");

            double dx = ex - sx, dy = ey - sy;
            double len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 1) throw new ArgumentException("벽 길이가 너무 짧습니다.");
            double nx = -dy / len * t, ny = dx / len * t;

            using var tr = Db.TransactionManager.StartTransaction();
            var bt = (BlockTable)tr.GetObject(Db.BlockTableId, OpenMode.ForRead);
            var ms = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);
            EnsureLayer(tr, layer);

            void AddLine(double ax, double ay, double bx, double by)
            {
                var l = new Line(new Point3d(ax, ay, 0), new Point3d(bx, by, 0)) { Layer = layer };
                ms.AppendEntity(l); tr.AddNewlyCreatedDBObject(l, true);
            }

            AddLine(sx + nx, sy + ny, ex + nx, ey + ny);
            AddLine(sx - nx, sy - ny, ex - nx, ey - ny);
            AddLine(sx - nx, sy - ny, sx + nx, sy + ny);
            AddLine(ex - nx, ey - ny, ex + nx, ey + ny);
            tr.Commit();
            return new { drawn = "wall" };
        }

        private static object SetupLayers()
        {
            var layers = new Dictionary<string, short>
            {
                { "A-WALL", 7  },  // 흰색 — 벽
                { "A-DOOR", 4  },  // 청록 — 문
                { "A-WIND", 5  },  // 파랑 — 창문
                { "A-ROOM", 3  },  // 초록 — 공간 경계
                { "A-DIMS", 2  },  // 노랑 — 치수
                { "A-TEXT", 1  },  // 빨강 — 텍스트
                { "A-GRID", 8  },  // 회색 — 그리드
            };

            using var tr = Db.TransactionManager.StartTransaction();
            var lt = (LayerTable)tr.GetObject(Db.LayerTableId, OpenMode.ForWrite);
            foreach (var (name, color) in layers)
            {
                if (!lt.Has(name))
                {
                    var layer = new LayerTableRecord
                    {
                        Name  = name,
                        Color = Autodesk.AutoCAD.Colors.Color.FromColorIndex(
                            Autodesk.AutoCAD.Colors.ColorMethod.ByAci, color),
                    };
                    lt.Add(layer);
                    tr.AddNewlyCreatedDBObject(layer, true);
                }
            }
            tr.Commit();
            return new { layersCreated = layers.Count };
        }

        // ─── 평면도 특화 도구 구현 ────────────────────────────

        private static object InsertDoor(JObject p)
        {
            double cx = D(p, "x"), cy = D(p, "y");
            double w  = D(p, "width", 900);
            double angle = D(p, "angle", 0) * Math.PI / 180.0;
            string type  = S(p, "type", "single");
            string layer = S(p, "layer", "A-DOOR");

            using var tr = Db.TransactionManager.StartTransaction();
            var bt = (BlockTable)tr.GetObject(Db.BlockTableId, OpenMode.ForRead);
            var ms = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);
            EnsureLayer(tr, layer);

            // 문 표현: 벽 선분 + 호(아크)
            var doorLine = new Line(new Point3d(cx, cy, 0), new Point3d(cx + w, cy, 0))
            { Layer = layer };
            var arc = new Arc(new Point3d(cx, cy, 0), w, 0, Math.PI / 2);
            arc.Layer = layer;

            // 회전 적용
            if (Math.Abs(angle) > 1e-6)
            {
                var pivot = new Point3d(cx, cy, 0);
                var mat = Matrix3d.Rotation(angle, Vector3d.ZAxis, pivot);
                doorLine.TransformBy(mat);
                arc.TransformBy(mat);
            }

            ms.AppendEntity(doorLine); tr.AddNewlyCreatedDBObject(doorLine, true);
            ms.AppendEntity(arc);      tr.AddNewlyCreatedDBObject(arc, true);
            tr.Commit();
            return new { inserted = "door", type };
        }

        private static object InsertWindow(JObject p)
        {
            double cx = D(p, "x"), cy = D(p, "y");
            double w  = D(p, "width", 1200);
            double angle = D(p, "angle", 0) * Math.PI / 180.0;
            string layer = S(p, "layer", "A-WIND");

            using var tr = Db.TransactionManager.StartTransaction();
            var bt = (BlockTable)tr.GetObject(Db.BlockTableId, OpenMode.ForRead);
            var ms = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);
            EnsureLayer(tr, layer);

            // 창문 표현: 3선 (외곽 2선 + 중간선)
            void AddL(double ax, double ay, double bx, double by)
            {
                var l = new Line(new Point3d(ax, ay, 0), new Point3d(bx, by, 0)) { Layer = layer };
                ms.AppendEntity(l); tr.AddNewlyCreatedDBObject(l, true);
            }
            AddL(cx,     cy - 50, cx + w, cy - 50);
            AddL(cx,     cy + 50, cx + w, cy + 50);
            AddL(cx,     cy - 50, cx,     cy + 50);
            AddL(cx + w, cy - 50, cx + w, cy + 50);
            AddL(cx,     cy,      cx + w, cy);

            tr.Commit();
            return new { inserted = "window" };
        }

        private static object AddRoomLabel(JObject p)
        {
            double x = D(p, "x"), y = D(p, "y");
            string name = S(p, "name", "공간");
            double? area = p["area"]?.Value<double>();
            double height = D(p, "height", 250);
            string layer = S(p, "layer", "A-TEXT");

            using var tr = Db.TransactionManager.StartTransaction();
            var bt = (BlockTable)tr.GetObject(Db.BlockTableId, OpenMode.ForRead);
            var ms = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);
            EnsureLayer(tr, layer);

            var text = new DBText
            {
                Position   = new Point3d(x, y, 0),
                TextString  = area.HasValue ? $"{name}\n{area:F1}㎡" : name,
                Height     = height,
                Layer      = layer,
            };
            ms.AppendEntity(text); tr.AddNewlyCreatedDBObject(text, true);
            tr.Commit();
            return new { inserted = "label", name };
        }

        private static object CreateApartment(JObject p)
        {
            double ox = D(p, "originX", 0), oy = D(p, "originY", 0);
            double area = D(p, "totalArea", 84);
            int rooms = p["rooms"]?.Value<int>() ?? 3;

            // 면적에 따른 대략적 외형 크기 (mm)
            double width  = Math.Sqrt(area * 1_000_000 * 1.6);
            double depth  = Math.Sqrt(area * 1_000_000 / 1.6);
            double wallT  = 200;

            SetupLayers();

            // 외벽
            DrawWallFromPoints(ox,         oy,          ox + width, oy,          wallT, "A-WALL");
            DrawWallFromPoints(ox + width, oy,          ox + width, oy + depth,  wallT, "A-WALL");
            DrawWallFromPoints(ox + width, oy + depth,  ox,         oy + depth,  wallT, "A-WALL");
            DrawWallFromPoints(ox,         oy + depth,  ox,         oy,          wallT, "A-WALL");

            // 거실/주방 구역 (전면 60%)
            double livingW = width * 0.6;
            DrawWallFromPoints(ox + livingW, oy, ox + livingW, oy + depth * 0.5, wallT, "A-WALL");

            // 공간 레이블
            AddRoomLabelAt(ox + livingW * 0.4, oy + depth * 0.25, "거실", area * 0.28);
            AddRoomLabelAt(ox + livingW * 0.8, oy + depth * 0.25, "주방/식당", area * 0.15);

            // 침실 배치 (후면)
            double roomW = width / rooms;
            for (int i = 0; i < rooms; i++)
            {
                double rx = ox + i * roomW;
                DrawWallFromPoints(rx + roomW, oy + depth * 0.5, rx + roomW, oy + depth, wallT, "A-WALL");
                string label = i == 0 ? "안방" : $"침실{i + 1}";
                AddRoomLabelAt(rx + roomW * 0.5, oy + depth * 0.75, label, area * 0.12);
            }

            return new { created = "apartment", areaSqm = area, rooms };
        }

        private static object CreateStore(JObject p)
        {
            double ox = D(p, "originX", 0), oy = D(p, "originY", 0);
            double w  = D(p, "width",  5000);
            double d  = D(p, "depth",  8000);
            bool hasBackRoom  = B(p, "hasBackRoom",  true);
            bool hasBathroom  = B(p, "hasBathroom",  true);
            double wallT = 200;

            SetupLayers();

            // 외벽
            DrawWallFromPoints(ox,     oy,     ox + w, oy,     wallT, "A-WALL");
            DrawWallFromPoints(ox + w, oy,     ox + w, oy + d, wallT, "A-WALL");
            DrawWallFromPoints(ox + w, oy + d, ox,     oy + d, wallT, "A-WALL");
            DrawWallFromPoints(ox,     oy + d, ox,     oy,     wallT, "A-WALL");

            double backDepth = d * 0.3;

            if (hasBackRoom)
            {
                DrawWallFromPoints(ox, oy + d - backDepth, ox + w, oy + d - backDepth, wallT, "A-WALL");
                AddRoomLabelAt(ox + w * 0.5, oy + d - backDepth * 0.5, "창고", null);
            }

            if (hasBathroom && hasBackRoom)
            {
                double bathroomW = w * 0.3;
                DrawWallFromPoints(ox + w - bathroomW, oy + d - backDepth,
                                   ox + w - bathroomW, oy + d, wallT, "A-WALL");
                AddRoomLabelAt(ox + w - bathroomW * 0.5, oy + d - backDepth * 0.5, "화장실", null);
            }

            AddRoomLabelAt(ox + w * 0.5, oy + (d - backDepth) * 0.5, "영업 공간", null);

            return new { created = "store", widthMm = w, depthMm = d };
        }

        private static object AddDimension(JObject p)
        {
            double x1 = D(p, "x1"), y1 = D(p, "y1");
            double x2 = D(p, "x2"), y2 = D(p, "y2");
            double offset = D(p, "offset", 500);
            string layer  = S(p, "layer", "A-DIMS");

            using var tr = Db.TransactionManager.StartTransaction();
            var bt = (BlockTable)tr.GetObject(Db.BlockTableId, OpenMode.ForRead);
            var ms = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);
            EnsureLayer(tr, layer);

            var dim = new AlignedDimension(
                new Point3d(x1, y1, 0),
                new Point3d(x2, y2, 0),
                new Point3d((x1 + x2) / 2, (y1 + y2) / 2 + offset, 0),
                "", Db.Dimstyle)
            { Layer = layer };

            ms.AppendEntity(dim); tr.AddNewlyCreatedDBObject(dim, true);
            tr.Commit();
            return new { inserted = "dimension" };
        }

        // ─── 내부 헬퍼 ────────────────────────────────────────

        private static void DrawWallFromPoints(double sx, double sy, double ex, double ey, double thickness, string layer)
        {
            var fake = new JObject
            {
                ["startX"]    = sx, ["startY"]    = sy,
                ["endX"]      = ex, ["endY"]      = ey,
                ["thickness"] = thickness,
                ["layer"]     = layer,
            };
            DrawWall(fake);
        }

        private static void AddRoomLabelAt(double x, double y, string name, double? area)
        {
            var fake = new JObject
            {
                ["x"] = x, ["y"] = y,
                ["name"]   = name,
                ["height"] = 300,
                ["layer"]  = "A-TEXT",
            };
            if (area.HasValue) fake["area"] = area.Value;
            AddRoomLabel(fake);
        }
    }
}
