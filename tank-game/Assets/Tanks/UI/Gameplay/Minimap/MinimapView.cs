using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tanks.UI.Gameplay.Minimap
{
    [DefaultExecutionOrder(1000)]
    public sealed class MinimapView : ViewBase<MinimapViewModel>
    {
        private const float PULSE_DURATION = 0.8f;
        private const float MAX_WIDTH = 360;
        private const float MAX_HEIGHT = 270;
        private const float VIEWPORT_WIDTH_FRACTION = 0.35f;
        private const float VIEWPORT_HEIGHT_FRACTION = 0.3f;
        private static readonly Color _teamColor = new Color32(84, 232, 120, 255);
        private static readonly Color _enemyColor = new Color(1, 0.23f, 0.23f);
        private static readonly Color _outlineColor = new Color32(16, 23, 29, 255);
        private static readonly Func<MinimapAffiliation, Color> _getMarkerColor =
            GetMarkerColor;

        [SerializeField] private bool _allowUnassignedOpponents;

        private VisualElement _root;
        private VisualElement _walls;
        private VisualElement _zone;
        private VisualElement _markers;
        private MinimapMap _map;
        private Rect? _safeArea;
        private readonly MinimapGroundCircle _groundCircle = new MinimapGroundCircle();
        private readonly MinimapMesh _pickupMesh = new MinimapMesh();
        private readonly MinimapMesh _projectileMesh = new MinimapMesh();
        private readonly MinimapMesh _wallMesh = new MinimapMesh();
        private readonly MinimapMesh _vignetteMesh = new MinimapMesh();
        private readonly MinimapMesh _dangerZoneMesh = new MinimapMesh();
        private readonly MinimapMesh _groundCircleMesh = new MinimapMesh();

        protected override void OnDestroy()
        {
            _pickupMesh.Dispose();
            _projectileMesh.Dispose();
            _wallMesh.Dispose();
            _vignetteMesh.Dispose();
            _dangerZoneMesh.Dispose();
            _groundCircleMesh.Dispose();
        }

        protected override VisualElement GetRootElement() => _root;

        protected override void Initialize(VisualElement root)
        {
            _root = root.Q("Minimap");
            _walls = new VisualElement { pickingMode = PickingMode.Ignore };
            VisualElement vignette = new VisualElement { pickingMode = PickingMode.Ignore };
            _zone = new VisualElement { pickingMode = PickingMode.Ignore };
            _markers = new VisualElement { pickingMode = PickingMode.Ignore };

            _walls.AddToClassList("minimap__arena");
            _zone.AddToClassList("minimap__arena");
            _markers.AddToClassList("minimap__arena");
            vignette.StretchToParentSize();
            vignette.generateVisualContent += context =>
                MinimapGeometry.DrawVignette(
                    context, _vignetteMesh, vignette.contentRect.size);

            _walls.generateVisualContent += DrawWalls;
            _zone.generateVisualContent += DrawDangerZone;
            _markers.generateVisualContent += DrawMarkers;
            _root.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            _root.parent.RegisterCallback<GeometryChangedEvent>(OnViewportChanged);
            _root.Add(_walls);
            _root.Add(vignette);
            _root.Add(_zone);
            _root.Add(_markers);
        }

        protected override void Bind(MinimapViewModel viewModel)
        {
            viewModel.Initialize(PULSE_DURATION, _allowUnassignedOpponents);
            SetMap(viewModel.Map);
        }

        protected override void Unbind(MinimapViewModel viewModel) => SetMap(null);

        private void LateUpdate()
        {
            if (ViewModel == null) return;

            ViewModel.Tick(Time.unscaledDeltaTime);

            if (_map != ViewModel.Map) SetMap(ViewModel.Map);

            SetSafeArea(ViewModel.SafeArea);
            _markers.MarkDirtyRepaint();
        }

        private void SetMap(MinimapMap map)
        {
            _map = map;
            SetSafeArea(null);
            Visibility state = map == null ? Visibility.Hidden : Visibility.Visible;

            _root.style.visibility = state;
            ResizeFrame();
            FitArena();
            _walls.MarkDirtyRepaint();
        }

        private void OnGeometryChanged(GeometryChangedEvent evt) => FitArena();

        private void OnViewportChanged(GeometryChangedEvent evt) => ResizeFrame();

        private void ResizeFrame()
        {
            if (_map == null) return;

            Vector2 viewport = _root.parent.contentRect.size;
            IResolvedStyle style = _root.resolvedStyle;
            float horizontalInset = style.paddingLeft + style.paddingRight +
                style.borderLeftWidth + style.borderRightWidth;
            float verticalInset = style.paddingTop + style.paddingBottom +
                style.borderTopWidth + style.borderBottomWidth;
            float maxWidth = Mathf.Min(MAX_WIDTH, viewport.x * VIEWPORT_WIDTH_FRACTION);
            float maxHeight = Mathf.Min(MAX_HEIGHT, viewport.y * VIEWPORT_HEIGHT_FRACTION);
            float width = maxWidth - horizontalInset;
            float height = maxHeight - verticalInset;

            if (width <= 0 || height <= 0 || float.IsNaN(width) || float.IsNaN(height))
                return;

            Vector2 arenaSize = _map.Fit(new Rect(0, 0, width, height)).size;

            _root.style.width = arenaSize.x + horizontalInset;
            _root.style.height = arenaSize.y + verticalInset;
        }

        private void FitArena()
        {
            Rect panel = _root.contentRect;

            if (_map == null || panel.width <= 0 || panel.height <= 0 ||
                float.IsNaN(panel.width) || float.IsNaN(panel.height)) return;

            Rect arena = _map.Fit(panel);

            FitLayer(_walls, arena);
            FitLayer(_zone, arena);
            FitLayer(_markers, arena);
        }

        private static void FitLayer(VisualElement layer, Rect arena)
        {
            layer.style.left = arena.x;
            layer.style.top = arena.y;
            layer.style.width = arena.width;
            layer.style.height = arena.height;
        }

        private void SetSafeArea(Rect? safeArea)
        {
            if (System.Nullable.Equals(_safeArea, safeArea)) return;

            _safeArea = safeArea;
            _zone.MarkDirtyRepaint();
        }

        private void DrawDangerZone(MeshGenerationContext context)
        {
            if (_safeArea is not Rect safeArea) return;

            MinimapGeometry.DrawDangerZone(
                context, _dangerZoneMesh, safeArea, _zone.contentRect.size);
        }

        private void DrawWalls(MeshGenerationContext context)
        {
            if (_map == null) return;

            MinimapGeometry.DrawWalls(
                context, _wallMesh, _map.Walls, _walls.contentRect.size);
        }

        private void DrawMarkers(MeshGenerationContext context)
        {
            if (ViewModel == null || _map == null) return;

            Vector2 size = _markers.contentRect.size;
            Painter2D painter = context.painter2D;

            foreach (var (position, _, affiliation) in ViewModel.Tanks)
            {
                if (affiliation != MinimapAffiliation.Local) continue;

                _groundCircle.Draw(
                    context, _groundCircleMesh, _map.Walls, size,
                    Vector2.Scale(position, size));
                break;
            }

            MinimapGeometry.DrawPickups(context, _pickupMesh, ViewModel.Pickups, size);

            foreach (var (position, progress) in ViewModel.Pulses)
            {
                DrawPulse(painter, Vector2.Scale(position, size), progress);
            }

            MinimapGeometry.DrawProjectiles(
                context, _projectileMesh, ViewModel.Projectiles, size, _getMarkerColor);

            foreach (var (position, aim, affiliation) in ViewModel.Tanks)
            {
                DrawTank(painter, Vector2.Scale(position, size), aim, affiliation);
            }
        }

        private static Color GetMarkerColor(MinimapAffiliation affiliation)
        {
            return affiliation switch
            {
                MinimapAffiliation.Local => Color.white,
                MinimapAffiliation.Teammate => _teamColor,
                MinimapAffiliation.Enemy => _enemyColor,
                _ => Color.gray
            };
        }

        private static void DrawTank(
            Painter2D painter,
            Vector2 position,
            Vector2 aim,
            MinimapAffiliation affiliation)
        {
            float radius = affiliation == MinimapAffiliation.Local ? 7 : 5.5f;
            Color color = GetMarkerColor(affiliation);

            if (aim != Vector2.zero)
            {
                Vector2 side = new Vector2(-aim.y, aim.x) * (radius * 0.65f);
                Vector2 shaft = position + aim * (radius * 0.8f);

                painter.fillColor = color;
                painter.BeginPath();
                painter.MoveTo(shaft + side);
                painter.LineTo(position + aim * (radius * 2.2f));
                painter.LineTo(shaft - side);
                painter.ClosePath();
                painter.Fill();
            }

            FillDot(painter, position, radius + 1, _outlineColor);
            FillDot(painter, position, radius, color);
        }

        private static void DrawPulse(
            Painter2D painter, Vector2 position, float progress)
        {
            Color color = _enemyColor;
            float radius = Mathf.Lerp(4, 13, progress);

            color.a = 1 - progress;
            FillDot(painter, position, 3, color);
            painter.strokeColor = color;
            painter.lineWidth = 1.5f;
            painter.BeginPath();
            painter.Arc(position, radius, 0, 360);
            painter.ClosePath();
            painter.Stroke();
        }

        private static void FillDot(
            Painter2D painter, Vector2 position, float radius, Color color)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.Arc(position, radius, 0, 360);
            painter.ClosePath();
            painter.Fill();
        }
    }
}
