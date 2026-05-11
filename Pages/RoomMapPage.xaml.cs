using iNKORE.UI.WPF.Modern.Controls;
using Registiq.Entities;
using Registiq.Localization;
using Registiq.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using MessageBox = iNKORE.UI.WPF.Modern.Controls.MessageBox;
using Page = iNKORE.UI.WPF.Modern.Controls.Page;

namespace Registiq.Pages
{
    public partial class RoomMapPage : Page
    {
        // ─── Constants ────────────────────────────────────────────────────
        private const double CanvasW = 2400;
        private const double CanvasH = 1600;
        private const double ZoomMin = 0.25;
        private const double ZoomMax = 3.0;
        private const double ZoomStep = 0.20;
        private const double ZoomWheelFactor = 0.10;
        private const double GridSize = 20;
        private const double MinRoomSize = 60;
        private const double DragThreshold = 4;
        private const double ResizeHandleSize = 12;

        // Room visual colors
        private static readonly Color RoomFill = Color.FromArgb(70, 74, 144, 217);
        private static readonly Color RoomFillSelected = Color.FromArgb(130, 74, 144, 217);
        private static readonly Color RoomStroke = Color.FromArgb(200, 74, 144, 217);
        private static readonly Color RoomStrokeSelected = Color.FromArgb(255, 30, 110, 200);
        private static readonly Color RoomStrokeHover = Color.FromArgb(255, 120, 180, 240);
        private static readonly Color RoomFillDrop = Color.FromArgb(140, 40, 200, 100);

        // ─── State ────────────────────────────────────────────────────────
        private RoomLayout _layout = new();
        private List<Equipment> _allEquipment = new();
        private List<Inventory> _allInventories = new();
        private readonly DatabaseService _databaseService;

        // Floor state
        private FloorData _currentFloor;

        // Selection
        private RoomData _selectedRoom;
        private Border _selectedBorder;

        // Drawing
        private bool _isDrawMode;
        private bool _isDrawing;
        private Point _drawStart;
        private Rectangle _previewRect;

        // Room dragging
        private bool _isPendingRoomDrag;
        private bool _isDraggingRoom;
        private Point _roomPointerStart;
        private Point _dragOffset;
        private Rect _dragStartBounds;
        private Border _draggingBorder;

        // Equipment drag-drop
        private Equipment _draggingEquipment;
        private RoomData _sourceRoom;
        private Border _dropTargetBorder;

        // Room resizing
        private bool _isResizingRoom;
        private ResizeDirection _resizeDirection;
        private Border _resizingBorder;
        private Rect _resizeStartBounds;
        private Rect _resizeLiveBounds;

        private bool _isDirty;

        // Pan (middle-mouse)
        private bool _isPanning;
        private Point _panStart;
        private double _panScrollX;
        private double _panScrollY;

        // Zoom
        private double _zoomScale = 1.0;

        // Room ID → Border
        private readonly Dictionary<string, Border> _roomVisuals = new();

        private enum ResizeDirection
        {
            None,
            North,
            South,
            East,
            West,
            NorthEast,
            NorthWest,
            SouthEast,
            SouthWest
        }

        private string GetString(string key) => LocalizationManager.Instance.GetString(key);

        private sealed class RoomEquipmentEntry
        {
            public Equipment Eq { get; init; }
            public Inventory? Inv { get; init; }
            public string Title { get; init; }
            public string ListSecondLine { get; init; }
        }

        public RoomMapPage()
        {
            InitializeComponent();
            _databaseService = new DatabaseService();
            Loaded += RoomMapPage_Loaded;
        }

        private async void RoomMapPage_Loaded(object sender, RoutedEventArgs e)
        {
            _layout = await RoomMapService.LoadAsync();
            _allEquipment = await _databaseService.GetAllEquipmentAsync();
            _allInventories = await _databaseService.GetAllInventoryAsync();
            _currentFloor = _layout.Floors.OrderBy(f => f.Order).FirstOrDefault();
            NormalizeEquipmentAssignments();
            RebuildFloorTabs();
            RedrawAll();
            MarkClean();
        }

        // ═══════════════════════════════════════════════════════════════
        //  FLOOR MANAGEMENT
        // ═══════════════════════════════════════════════════════════════

        private void RebuildFloorTabs()
        {
            FloorTabsPanel.Children.Clear();
            foreach (var floor in _layout.Floors.OrderBy(f => f.Order))
            {
                var rb = new RadioButton
                {
                    Style = (Style)FindResource("FloorTabStyle"),
                    Content = floor.Name,
                    Tag = floor.Id,
                    IsChecked = floor.Id == _currentFloor?.Id
                };
                rb.Checked += FloorTab_Checked;
                rb.MouseDoubleClick += FloorTab_DoubleClick;
                FloorTabsPanel.Children.Add(rb);
            }

            DeleteFloorButton.IsEnabled = _layout.Floors.Count > 1;
        }

        private void FloorTab_Checked(object sender, RoutedEventArgs e)
        {
            var rb = (RadioButton)sender;
            var floorId = (string)rb.Tag;
            var floor = _layout.Floors.FirstOrDefault(f => f.Id == floorId);
            if (floor != null && floor.Id != _currentFloor?.Id)
                SwitchToFloor(floor);
        }

        private async void FloorTab_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            var rb = (RadioButton)sender;
            var floorId = (string)rb.Tag;
            var floor = _layout.Floors.FirstOrDefault(f => f.Id == floorId);
            if (floor == null) return;

            var newName = await PromptTextAsync(GetString("RenameFloor"), floor.Name);
            if (newName == null) return;

            floor.Name = newName;
            RebuildFloorTabs();
        }

        private void SwitchToFloor(FloorData floor)
        {
            _currentFloor = floor;
            SelectRoom(null, null);
            RedrawAll();
        }

        private async void AddFloor_Click(object sender, RoutedEventArgs e)
        {
            int num = _layout.Floors.Count + 1;
            string defaultName = GetString("Floor") + " " + num;
            var name = await PromptTextAsync(GetString("AddFloor"), defaultName);
            if (name == null) return;

            var floor = new FloorData
            {
                Name = name,
                Order = _layout.Floors.Count
            };
            _layout.Floors.Add(floor);
            _currentFloor = floor;
            MarkDirty();
            RebuildFloorTabs();
            RedrawAll();
        }

        private async void RenameFloor_Click(object sender, RoutedEventArgs e)
        {
            if (_currentFloor == null) return;
            var newName = await PromptTextAsync(GetString("RenameFloor"), _currentFloor.Name);
            if (newName == null) return;

            _currentFloor.Name = newName;
            MarkDirty();
            RebuildFloorTabs();
        }

        private async void DeleteFloor_Click(object sender, RoutedEventArgs e)
        {
            if (_currentFloor == null || _layout.Floors.Count <= 1) return;

            var result = MessageBox.Show(
                string.Format(GetString("ConfirmDeleteFloor"), _currentFloor.Name),
                GetString("Confirm"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            _layout.Floors.Remove(_currentFloor);

            // Re-order remaining floors
            for (int i = 0; i < _layout.Floors.Count; i++)
                _layout.Floors[i].Order = i;

            _currentFloor = _layout.Floors.OrderBy(f => f.Order).First();
            MarkDirty();
            RebuildFloorTabs();
            RedrawAll();
        }

        // ═══════════════════════════════════════════════════════════════
        //  ZOOM
        // ═══════════════════════════════════════════════════════════════

        private void ZoomIn_Click(object sender, RoutedEventArgs e)
            => ApplyZoom(_zoomScale + ZoomStep, null);

        private void ZoomOut_Click(object sender, RoutedEventArgs e)
            => ApplyZoom(_zoomScale - ZoomStep, null);

        private void ZoomReset_Click(object sender, RoutedEventArgs e)
            => ApplyZoom(1.0, null);

        private void Canvas_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (Keyboard.Modifiers != ModifierKeys.Control)
                return;

            e.Handled = true;
            var factor = e.Delta > 0 ? ZoomWheelFactor : -ZoomWheelFactor;
            var cursorPos = e.GetPosition(MapCanvas);
            ApplyZoom(_zoomScale + factor, cursorPos);
        }

        private void ApplyZoom(double newScale, Point? cursorInCanvas)
        {
            double oldScale = _zoomScale;
            newScale = Math.Max(ZoomMin, Math.Min(ZoomMax, newScale));

            if (Math.Abs(newScale - oldScale) < 0.001) return;

            _zoomScale = newScale;
            CanvasScale.ScaleX = _zoomScale;
            CanvasScale.ScaleY = _zoomScale;

            ZoomLabel.Text = $"{(int)Math.Round(_zoomScale * 100)}%";

            // Cursor-centered scroll adjustment
            if (cursorInCanvas.HasValue)
            {
                var p = cursorInCanvas.Value;
                double scrollX = MapScrollViewer.HorizontalOffset + p.X * (newScale - oldScale);
                double scrollY = MapScrollViewer.VerticalOffset + p.Y * (newScale - oldScale);
                MapScrollViewer.ScrollToHorizontalOffset(scrollX);
                MapScrollViewer.ScrollToVerticalOffset(scrollY);
            }
        }

        // ═══════════════════════════════════════════════════════════════
        //  PAN (middle mouse button)
        // ═══════════════════════════════════════════════════════════════

        private void Canvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Middle) return;
            _isPanning = true;
            _panStart = e.GetPosition(MapScrollViewer);
            _panScrollX = MapScrollViewer.HorizontalOffset;
            _panScrollY = MapScrollViewer.VerticalOffset;
            MapCanvas.CaptureMouse();
            MapCanvas.Cursor = Cursors.SizeAll;
            e.Handled = true;
        }

        // ═══════════════════════════════════════════════════════════════
        //  DRAWING MODE
        // ═══════════════════════════════════════════════════════════════

        private void DrawModeToggle_Checked(object sender, RoutedEventArgs e)
        {
            _isDrawMode = true;
            MapCanvas.Cursor = Cursors.Cross;
        }

        private void DrawModeToggle_Unchecked(object sender, RoutedEventArgs e)
        {
            _isDrawMode = false;
            MapCanvas.Cursor = Cursors.Arrow;
            CancelDrawing();
        }

        // ═══════════════════════════════════════════════════════════════
        //  CANVAS MOUSE EVENTS
        // ═══════════════════════════════════════════════════════════════

        private void Canvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource != MapCanvas) return;

            if (!_isDrawMode)
            {
                SelectRoom(null, null);
                return;
            }

            _isDrawing = true;
            _drawStart = SnapPoint(e.GetPosition(MapCanvas));

            _previewRect = new Rectangle
            {
                Stroke = new SolidColorBrush(RoomStroke),
                StrokeThickness = 2,
                StrokeDashArray = new DoubleCollection { 4, 2 },
                Fill = new SolidColorBrush(RoomFill)
            };

            Canvas.SetLeft(_previewRect, _drawStart.X);
            Canvas.SetTop(_previewRect, _drawStart.Y);
            MapCanvas.Children.Add(_previewRect);
            MapCanvas.CaptureMouse();
            e.Handled = true;
        }

        private void Canvas_MouseMove(object sender, MouseEventArgs e)
        {
            // Pan with middle mouse
            if (_isPanning)
            {
                if (e.MiddleButton != MouseButtonState.Pressed)
                {
                    EndPan();
                    return;
                }
                var pos = e.GetPosition(MapScrollViewer);
                MapScrollViewer.ScrollToHorizontalOffset(_panScrollX - (pos.X - _panStart.X));
                MapScrollViewer.ScrollToVerticalOffset(_panScrollY - (pos.Y - _panStart.Y));
                return;
            }

            if (_isDrawing && _previewRect != null)
            {
                var rect = CreateSnappedRect(_drawStart, e.GetPosition(MapCanvas));
                ApplyRectToFrameworkElement(_previewRect, rect);
                return;
            }

            if ((_isPendingRoomDrag || _isDraggingRoom) && _draggingBorder != null)
            {
                if (e.LeftButton != MouseButtonState.Pressed)
                {
                    CancelRoomPointerState();
                    return;
                }

                var pos = e.GetPosition(MapCanvas);
                if (_isPendingRoomDrag && !_isDraggingRoom)
                {
                    if (Math.Abs(pos.X - _roomPointerStart.X) < DragThreshold &&
                        Math.Abs(pos.Y - _roomPointerStart.Y) < DragThreshold)
                        return;

                    _isPendingRoomDrag = false;
                    _isDraggingRoom = true;
                    _draggingBorder.Cursor = Cursors.SizeAll;
                }

                if (_isDraggingRoom)
                {
                    var newX = pos.X - _dragOffset.X;
                    var newY = pos.Y - _dragOffset.Y;
                    var snappedBounds = NormalizeBounds(new Rect(newX, newY, _dragStartBounds.Width, _dragStartBounds.Height));
                    ApplyBoundsToBorder(_draggingBorder, snappedBounds);
                }
            }
        }

        private void Canvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            MapCanvas.ReleaseMouseCapture();

            if (_isDrawing)
            {
                _isDrawing = false;
                var rect = CreateSnappedRect(_drawStart, e.GetPosition(MapCanvas));

                MapCanvas.Children.Remove(_previewRect);
                _previewRect = null;

                if (rect.Width < MinRoomSize || rect.Height < MinRoomSize) return;
                if (_currentFloor == null) return;
                if (IntersectsAnyRoom(rect))
                {
                    SnackbarService.ShowWarning(GetString("RoomOverlapWarning"), GetString("Information"));
                    return;
                }

                var room = new RoomData
                {
                    Name = GetString("NewRoom"),
                    X = rect.X,
                    Y = rect.Y,
                    Width = rect.Width,
                    Height = rect.Height
                };

                _currentFloor.Rooms.Add(room);
                var border = CreateRoomVisual(room);
                _roomVisuals[room.Id] = border;
                MapCanvas.Children.Add(border);
                MarkDirty();
                SelectRoom(room, border);

                RoomNameTextBox.Focus();
                RoomNameTextBox.SelectAll();
                return;
            }

            if ((_isPendingRoomDrag || _isDraggingRoom) && _draggingBorder != null)
            {
                var room = _currentFloor?.Rooms.FirstOrDefault(r => r.Id == (string)_draggingBorder.Tag);
                if (room != null && _isDraggingRoom)
                {
                    var newBounds = GetBorderBounds(_draggingBorder);
                    if (IntersectsAnyRoom(newBounds, room.Id))
                    {
                        ApplyBoundsToBorder(_draggingBorder, _dragStartBounds);
                        SnackbarService.ShowWarning(GetString("RoomMoveOverlapWarning"), GetString("Information"));
                    }
                    else
                    {
                        room.X = newBounds.X;
                        room.Y = newBounds.Y;
                        MarkDirty();
                    }
                }
                CancelRoomPointerState();
            }
        }

        private void Canvas_MouseLeave(object sender, MouseEventArgs e)
        {
            EndPan();
            if (_isDrawing)
            {
                CancelDrawing();
            }
        }

        private void EndPan()
        {
            if (!_isPanning) return;
            _isPanning = false;
            MapCanvas.ReleaseMouseCapture();
            MapCanvas.Cursor = _isDrawMode ? Cursors.Cross : Cursors.Arrow;
        }

        // ═══════════════════════════════════════════════════════════════
        //  ROOM BORDER INTERACTIONS
        // ═══════════════════════════════════════════════════════════════

        private Border CreateRoomVisual(RoomData room)
        {
            var border = new Border
            {
                Width = room.Width,
                Height = room.Height,
                Background = new SolidColorBrush(RoomFill),
                BorderBrush = new SolidColorBrush(RoomStroke),
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(6),
                Cursor = Cursors.Hand,
                Tag = room.Id,
                AllowDrop = true
            };

            // Equipment count badge (top-right)
            var badge = new Border
            {
                CornerRadius = new CornerRadius(12),
                Background = new SolidColorBrush(Color.FromArgb(230, 30, 100, 200)),
                Padding = new Thickness(9, 3, 9, 3),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 6, 6, 0),
                Visibility = Visibility.Collapsed
            };
            var badgeText = new TextBlock
            {
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White
            };
            badge.Child = badgeText;

            var nameBlock = new TextBlock
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
                FontSize = 13,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(6)
            };

            var grid = new Grid();
            grid.Children.Add(nameBlock);
            grid.Children.Add(badge);
            AddResizeHandles(grid);
            border.Child = grid;

            Canvas.SetLeft(border, room.X);
            Canvas.SetTop(border, room.Y);

            border.MouseLeftButtonDown += RoomBorder_MouseLeftButtonDown;
            border.MouseMove += RoomBorder_MouseMove;
            border.MouseLeftButtonUp += RoomBorder_MouseLeftButtonUp;
            border.MouseDown += Canvas_MouseDown;
            border.MouseEnter += RoomBorder_MouseEnter;
            border.MouseLeave += RoomBorder_MouseLeave;
            border.Drop += RoomBorder_Drop;
            border.DragEnter += RoomBorder_DragEnter;
            border.DragLeave += RoomBorder_DragLeave;

            // Tooltip with equipment names
            border.ToolTipOpening += RoomBorder_ToolTipOpening;
            border.ToolTip = new ToolTip();

            UpdateRoomVisual(border, room);
            return border;
        }

        private void RoomBorder_ToolTipOpening(object sender, ToolTipEventArgs e)
        {
            var border = (Border)sender;
            var room = _currentFloor?.Rooms.FirstOrDefault(r => r.Id == (string)border.Tag);
            if (room == null) return;

            var tt = (ToolTip)border.ToolTip;
            if (room.EquipmentIds.Count == 0)
            {
                tt.Content = GetString("NoEquipmentInRoom");
                return;
            }

            var panel = new StackPanel { Margin = new Thickness(4) };
            panel.Children.Add(new TextBlock
            {
                Text = room.Name,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 4)
            });
            foreach (var id in room.EquipmentIds)
            {
                var entry = CreateRoomEquipmentEntry(id);
                var eq = entry?.Eq;
                if (eq == null) continue;
                panel.Children.Add(new TextBlock
                {
                    Text = $"• {entry.Title} ({entry.ListSecondLine})",
                    FontSize = 11
                });
            }
            tt.Content = panel;
        }

        private void UpdateRoomVisual(Border border, RoomData room)
        {
            if (border.Child is not Grid grid) return;
            var nameBlock = grid.Children.OfType<TextBlock>().FirstOrDefault();
            var badge = grid.Children.OfType<Border>().FirstOrDefault();
            var badgeText = badge?.Child as TextBlock;

            if (nameBlock != null) nameBlock.Text = room.Name;

            int count = room.EquipmentIds.Count;
            if (badge != null)
            {
                badge.Visibility = count > 0 ? Visibility.Visible : Visibility.Collapsed;
                if (badgeText != null) badgeText.Text = count.ToString();
            }

            byte alpha = (byte)Math.Min(50 + count * 15, 160);
            bool isSelected = _selectedRoom?.Id == room.Id;
            bool isHovered = ReferenceEquals(border, _dropTargetBorder) || border.IsMouseOver;

            foreach (var thumb in grid.Children.OfType<Thumb>())
                thumb.Visibility = isSelected ? Visibility.Visible : Visibility.Collapsed;

            border.Background = new SolidColorBrush(isSelected
                ? RoomFillSelected
                : Color.FromArgb(alpha, 74, 144, 217));
            border.BorderBrush = new SolidColorBrush(
                ReferenceEquals(border, _dropTargetBorder)
                    ? RoomFillDrop
                    : isSelected
                        ? RoomStrokeSelected
                        : isHovered
                            ? RoomStrokeHover
                            : RoomStroke);
            border.BorderThickness = new Thickness(isSelected ? 3 : isHovered ? 2.5 : 2);
        }

        private void RoomBorder_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource is Thumb) return;

            var border = (Border)sender;
            var room = _currentFloor?.Rooms.FirstOrDefault(r => r.Id == (string)border.Tag);
            if (room == null) return;

            SelectRoom(room, border);

            _isPendingRoomDrag = true;
            _draggingBorder = border;
            _roomPointerStart = e.GetPosition(MapCanvas);
            _dragOffset = e.GetPosition(border);
            _dragStartBounds = GetRoomBounds(room);
            MapCanvas.CaptureMouse();
            e.Handled = true;
        }

        private void RoomBorder_MouseMove(object sender, MouseEventArgs e)
        {
            Canvas_MouseMove(sender, e);
        }

        private void RoomBorder_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isPendingRoomDrag && !_isDraggingRoom) return;
            Canvas_MouseLeftButtonUp(sender, e);
            e.Handled = true;
        }

        private void RoomBorder_MouseEnter(object sender, MouseEventArgs e)
        {
            var border = (Border)sender;
            var room = _currentFloor?.Rooms.FirstOrDefault(r => r.Id == (string)border.Tag);
            if (room != null)
                UpdateRoomVisual(border, room);
        }

        private void RoomBorder_MouseLeave(object sender, MouseEventArgs e)
        {
            var border = (Border)sender;
            if (ReferenceEquals(border, _dropTargetBorder)) return;

            var room = _currentFloor?.Rooms.FirstOrDefault(r => r.Id == (string)border.Tag);
            if (room != null)
                UpdateRoomVisual(border, room);
        }

        // ═══════════════════════════════════════════════════════════════
        //  SELECTION
        // ═══════════════════════════════════════════════════════════════

        private void SelectRoom(RoomData room, Border border)
        {
            if (_selectedBorder != null && _selectedRoom != null)
                UpdateRoomVisual(_selectedBorder, _selectedRoom);

            _selectedRoom = room;
            _selectedBorder = border;

            if (room == null)
            {
                RoomInfoHeader.Text = GetString("NoRoomSelected");
                RoomDetailsPanelScroll.Visibility = Visibility.Collapsed;
                NoRoomHintBlock.Visibility = Visibility.Visible;
                DeleteRoomButton.IsEnabled = false;
                HideEquipmentDetails();
                UpdateTransferControlsState();
                return;
            }

            UpdateRoomVisual(border, room);

            RoomInfoHeader.Text = room.Name;
            DeleteRoomButton.IsEnabled = true;
            RoomDetailsPanelScroll.Visibility = Visibility.Visible;
            NoRoomHintBlock.Visibility = Visibility.Collapsed;

            RoomNameTextBox.TextChanged -= RoomNameTextBox_TextChanged;
            RoomNameTextBox.Text = room.Name;
            RoomNameTextBox.TextChanged += RoomNameTextBox_TextChanged;

            RefreshRoomEquipmentList();
            RefreshAvailableComboBox();
            HideEquipmentDetails();
            TransferRoomComboBox.ItemsSource = null;
            UpdateTransferControlsState();
        }

        private void RefreshRoomEquipmentList()
        {
            if (_selectedRoom == null)
            {
                RoomEquipmentListBox.ItemsSource = null;
                return;
            }

            var items = _selectedRoom.EquipmentIds
                .Select(CreateRoomEquipmentEntry)
                .Where(x => x != null)
                .ToList();

            RoomEquipmentListBox.ItemsSource = items;
        }
        private Equipment? SelectedEquipment
            => (RoomEquipmentListBox.SelectedItem as RoomEquipmentEntry)?.Eq;

        private void RefreshAvailableComboBox()
        {
            if (_selectedRoom == null)
            {
                AvailableEquipmentComboBox.ItemsSource = null;
                AddEquipmentButton.IsEnabled = false;
                return;
            }

            var assigned = GetAssignedEquipmentIds(_selectedRoom.Id);
            AvailableEquipmentComboBox.ItemsSource = _allEquipment
                .Where(e => !assigned.Contains(e.ItemId))
                .OrderBy(e => e.Title)
                .ToList();
            AvailableEquipmentComboBox.SelectedIndex = -1;
            AddEquipmentButton.IsEnabled = AvailableEquipmentComboBox.Items.Count > 0;
        }

        // ═══════════════════════════════════════════════════════════════
        //  EQUIPMENT DETAILS PANEL
        // ═══════════════════════════════════════════════════════════════

        private void RoomEquipmentListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var entry = RoomEquipmentListBox.SelectedItem as RoomEquipmentEntry;
            if (entry == null) { HideEquipmentDetails(); return; }
            ShowEquipmentDetails(entry);
            RefreshTransferRoomComboBox();
        }

        private void ShowEquipmentDetails(RoomEquipmentEntry entry)
        {
            var eq = entry.Eq;
            var inv = entry.Inv;
            DetailTitle.Text = eq.Title ?? "—";
            DetailCategory.Text = eq.Category?.Name ?? "—";
            DetailPrice.Text = eq.Price.HasValue ? $"{eq.Price:N2} ₽" : "—";
            DetailAmount.Text = eq.Amount?.ToString() ?? "—";
            DetailInventory.Text = GetInventoryDisplay(eq, inv);
            DetailDepartment.Text = FirstNonEmpty(eq.CurrentDepartment, inv?.Status);
            DetailResponsible.Text = FirstNonEmpty(inv?.Employer?.FullName, eq.CurrentResponsiblePerson);
            EquipmentDetailsSection.Visibility = Visibility.Visible;
            UpdateTransferControlsState();
        }
        private void RefreshTransferRoomComboBox()
        {
            if (_currentFloor == null || _selectedRoom == null)
            {
                TransferRoomComboBox.ItemsSource = null;
                UpdateTransferControlsState();
                return;
            }

            TransferRoomComboBox.ItemsSource = _currentFloor.Rooms
                .Where(r => r.Id != _selectedRoom.Id)
                .OrderBy(r => r.Name)
                .ToList();
            TransferRoomComboBox.SelectedIndex = -1;
            UpdateTransferControlsState();
        }

        private void TransferEquipment_Click(object sender, RoutedEventArgs e)
        {
            var eq = SelectedEquipment;
            if (eq == null || _selectedRoom == null)
            {
                SnackbarService.ShowInfo(GetString("SelectEquipmentFirst"), GetString("Information"));
                return;
            }

            var targetRoom = TransferRoomComboBox.SelectedItem as RoomData;
            if (targetRoom == null)
            {
                SnackbarService.ShowInfo(GetString("SelectTargetRoomFirst"), GetString("Information"));
                return;
            }

            MoveEquipmentBetweenRooms(eq.ItemId, _selectedRoom, targetRoom);
            TransferRoomComboBox.SelectedIndex = -1;
            HideEquipmentDetails();
        }
        private void HideEquipmentDetails()
        {
            EquipmentDetailsSection.Visibility = Visibility.Collapsed;
            UpdateTransferControlsState();
        }

        // ═══════════════════════════════════════════════════════════════
        //  ROOM NAME EDITING
        // ═══════════════════════════════════════════════════════════════

        private void RoomNameTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_selectedRoom == null) return;
            _selectedRoom.Name = RoomNameTextBox.Text;
            RoomInfoHeader.Text = _selectedRoom.Name;
            if (_selectedBorder != null)
                UpdateRoomVisual(_selectedBorder, _selectedRoom);
            MarkDirty();
        }

        // ═══════════════════════════════════════════════════════════════
        //  EQUIPMENT ADD / REMOVE
        // ═══════════════════════════════════════════════════════════════

        private void AddEquipment_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedRoom == null) return;

            var equipment = AvailableEquipmentComboBox.SelectedItem as Equipment;
            if (equipment == null)
            {
                SnackbarService.ShowInfo(GetString("SelectEquipmentFirst"), GetString("Information"));
                return;
            }

            AssignEquipmentToRoom(equipment.ItemId, _selectedRoom);
            SnackbarService.ShowSuccess(GetString("EquipmentAddedToRoom"), GetString("Success"));
        }

        private void RemoveEquipment_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedRoom == null) return;

            var equipment = SelectedEquipment;
            if (equipment == null)
            {
                SnackbarService.ShowInfo(GetString("SelectEquipmentFirst"), GetString("Information"));
                return;
            }

            _selectedRoom.EquipmentIds.Remove(equipment.ItemId);
            HideEquipmentDetails();
            RefreshRoomEquipmentList();
            RefreshAvailableComboBox();
            UpdateRoomVisual(_selectedBorder, _selectedRoom);
            MarkDirty();
            SnackbarService.ShowSuccess(GetString("EquipmentRemovedFromRoom"), GetString("Success"));
        }

        // ═══════════════════════════════════════════════════════════════
        //  EQUIPMENT DRAG-DROP BETWEEN ROOMS
        // ═══════════════════════════════════════════════════════════════

        private void EquipmentList_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed) return;
            var equipment = SelectedEquipment;
            if (equipment == null) return;

            _draggingEquipment = equipment;
            _sourceRoom = _selectedRoom;
            DragDrop.DoDragDrop(RoomEquipmentListBox, equipment.ItemId, DragDropEffects.Move);
            _draggingEquipment = null;
            _sourceRoom = null;
        }

        private void Canvas_DragOver(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent(typeof(int)) ? DragDropEffects.Move : DragDropEffects.None;
            e.Handled = true;
        }

        private void Canvas_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(typeof(int))) return;
            var pos = e.GetPosition(MapCanvas);
            var targetRoom = FindRoomAtPoint(pos);
            if (targetRoom == null || _sourceRoom == null || targetRoom.Id == _sourceRoom.Id) return;
            MoveEquipmentBetweenRooms((int)e.Data.GetData(typeof(int)), _sourceRoom, targetRoom);
        }

        private void RoomBorder_DragEnter(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(typeof(int))) return;
            var border = (Border)sender;
            if ((string)border.Tag == _sourceRoom?.Id) return;

            _dropTargetBorder = border;
            var room = _currentFloor?.Rooms.FirstOrDefault(r => r.Id == (string)border.Tag);
            if (room != null) UpdateRoomVisual(border, room);
            e.Effects = DragDropEffects.Move;
            e.Handled = true;
        }

        private void RoomBorder_DragLeave(object sender, DragEventArgs e)
        {
            var border = (Border)sender;
            _dropTargetBorder = null;
            var room = _currentFloor?.Rooms.FirstOrDefault(r => r.Id == (string)border.Tag);
            if (room != null) UpdateRoomVisual(border, room);
        }

        private void RoomBorder_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(typeof(int))) return;
            var border = (Border)sender;
            var targetRoom = _currentFloor?.Rooms.FirstOrDefault(r => r.Id == (string)border.Tag);
            if (targetRoom == null || _sourceRoom == null || targetRoom.Id == _sourceRoom.Id) return;

            MoveEquipmentBetweenRooms((int)e.Data.GetData(typeof(int)), _sourceRoom, targetRoom);
            _dropTargetBorder = null;
            UpdateRoomVisual(border, targetRoom);
            e.Handled = true;
        }

        private void MoveEquipmentBetweenRooms(int itemId, RoomData source, RoomData target)
        {
            source.EquipmentIds.Remove(itemId);
            if (!target.EquipmentIds.Contains(itemId))
                target.EquipmentIds.Add(itemId);

            if (_roomVisuals.TryGetValue(source.Id, out var srcBorder))
                UpdateRoomVisual(srcBorder, source);
            if (_roomVisuals.TryGetValue(target.Id, out var dstBorder))
                UpdateRoomVisual(dstBorder, target);

            if (_selectedRoom?.Id == source.Id)
            {
                RefreshRoomEquipmentList();
                RefreshAvailableComboBox();
                HideEquipmentDetails();
            }
            else if (_selectedRoom?.Id == target.Id)
            {
                RefreshRoomEquipmentList();
                RefreshAvailableComboBox();
            }

            MarkDirty();
            SnackbarService.ShowSuccess(
                $"{GetString("EquipmentMovedToRoom")} → {target.Name}",
                GetString("Success"));
        }

        private RoomData FindRoomAtPoint(Point p)
        {
            if (_currentFloor == null) return null;
            foreach (var room in _currentFloor.Rooms.OrderByDescending(r => r.Width * r.Height))
            {
                if (p.X >= room.X && p.X <= room.X + room.Width &&
                    p.Y >= room.Y && p.Y <= room.Y + room.Height)
                    return room;
            }
            return null;
        }

        private void AddResizeHandles(Grid grid)
        {
            AddResizeHandle(grid, HorizontalAlignment.Left, VerticalAlignment.Top, ResizeDirection.NorthWest, Cursors.SizeNWSE);
            AddResizeHandle(grid, HorizontalAlignment.Center, VerticalAlignment.Top, ResizeDirection.North, Cursors.SizeNS);
            AddResizeHandle(grid, HorizontalAlignment.Right, VerticalAlignment.Top, ResizeDirection.NorthEast, Cursors.SizeNESW);
            AddResizeHandle(grid, HorizontalAlignment.Left, VerticalAlignment.Center, ResizeDirection.West, Cursors.SizeWE);
            AddResizeHandle(grid, HorizontalAlignment.Right, VerticalAlignment.Center, ResizeDirection.East, Cursors.SizeWE);
            AddResizeHandle(grid, HorizontalAlignment.Left, VerticalAlignment.Bottom, ResizeDirection.SouthWest, Cursors.SizeNESW);
            AddResizeHandle(grid, HorizontalAlignment.Center, VerticalAlignment.Bottom, ResizeDirection.South, Cursors.SizeNS);
            AddResizeHandle(grid, HorizontalAlignment.Right, VerticalAlignment.Bottom, ResizeDirection.SouthEast, Cursors.SizeNWSE);
        }

        private void AddResizeHandle(Grid grid, HorizontalAlignment horizontal, VerticalAlignment vertical, ResizeDirection direction, Cursor cursor)
        {
            var thumb = new Thumb
            {
                Width = ResizeHandleSize,
                Height = ResizeHandleSize,
                HorizontalAlignment = horizontal,
                VerticalAlignment = vertical,
                Margin = new Thickness(2),
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(RoomStrokeSelected),
                BorderThickness = new Thickness(1),
                Cursor = cursor,
                Visibility = Visibility.Collapsed,
                Tag = direction
            };
            thumb.DragStarted += ResizeThumb_DragStarted;
            thumb.DragDelta += ResizeThumb_DragDelta;
            thumb.DragCompleted += ResizeThumb_DragCompleted;
            grid.Children.Add(thumb);
        }

        private void ResizeThumb_DragStarted(object sender, DragStartedEventArgs e)
        {
            if (sender is not Thumb thumb || thumb.Parent is not Grid grid || grid.Parent is not Border border)
                return;

            var room = _currentFloor?.Rooms.FirstOrDefault(r => r.Id == (string)border.Tag);
            if (room == null) return;

            SelectRoom(room, border);
            _isResizingRoom = true;
            _resizeDirection = (ResizeDirection)thumb.Tag;
            _resizingBorder = border;
            _resizeStartBounds = GetRoomBounds(room);
            _resizeLiveBounds = _resizeStartBounds;
        }

        private void ResizeThumb_DragDelta(object sender, DragDeltaEventArgs e)
        {
            if (!_isResizingRoom || _resizingBorder == null) return;

            var nextBounds = ResizeBounds(_resizeLiveBounds, _resizeDirection, e.HorizontalChange, e.VerticalChange, snapToGrid: false);
            _resizeLiveBounds = nextBounds;
            ApplyBoundsToBorder(_resizingBorder, nextBounds);
        }

        private void ResizeThumb_DragCompleted(object sender, DragCompletedEventArgs e)
        {
            if (!_isResizingRoom || _resizingBorder == null)
                return;

            var room = _currentFloor?.Rooms.FirstOrDefault(r => r.Id == (string)_resizingBorder.Tag);
            if (room == null)
            {
                ClearResizeState();
                return;
            }

            var newBounds = NormalizeBounds(GetBorderBounds(_resizingBorder));
            if (IntersectsAnyRoom(newBounds, room.Id))
            {
                ApplyBoundsToBorder(_resizingBorder, _resizeStartBounds);
                SnackbarService.ShowWarning(GetString("RoomResizeOverlapWarning"), GetString("Information"));
            }
            else
            {
                ApplyBoundsToBorder(_resizingBorder, newBounds);
                room.X = newBounds.X;
                room.Y = newBounds.Y;
                room.Width = newBounds.Width;
                room.Height = newBounds.Height;
                MarkDirty();
            }

            ClearResizeState();
        }

        private Rect ResizeBounds(Rect startBounds, ResizeDirection direction, double horizontalChange, double verticalChange, bool snapToGrid)
        {
            double left = startBounds.Left;
            double top = startBounds.Top;
            double right = startBounds.Right;
            double bottom = startBounds.Bottom;

            switch (direction)
            {
                case ResizeDirection.North:
                case ResizeDirection.NorthEast:
                case ResizeDirection.NorthWest:
                    top += verticalChange;
                    break;
                case ResizeDirection.South:
                case ResizeDirection.SouthEast:
                case ResizeDirection.SouthWest:
                    bottom += verticalChange;
                    break;
            }

            switch (direction)
            {
                case ResizeDirection.West:
                case ResizeDirection.NorthWest:
                case ResizeDirection.SouthWest:
                    left += horizontalChange;
                    break;
                case ResizeDirection.East:
                case ResizeDirection.NorthEast:
                case ResizeDirection.SouthEast:
                    right += horizontalChange;
                    break;
            }

            if (right - left < MinRoomSize)
            {
                if (direction is ResizeDirection.West or ResizeDirection.NorthWest or ResizeDirection.SouthWest)
                    left = right - MinRoomSize;
                else
                    right = left + MinRoomSize;
            }

            if (bottom - top < MinRoomSize)
            {
                if (direction is ResizeDirection.North or ResizeDirection.NorthEast or ResizeDirection.NorthWest)
                    top = bottom - MinRoomSize;
                else
                    bottom = top + MinRoomSize;
            }

            return ClampBounds(new Rect(left, top, right - left, bottom - top), snapToGrid);
        }

        private RoomEquipmentEntry? CreateRoomEquipmentEntry(int id)
        {
            var eq = _allEquipment.FirstOrDefault(e => e.ItemId == id);
            if (eq == null) return null;

            var inv = _allInventories.FirstOrDefault(i => i.ItemId == id);
            return new RoomEquipmentEntry
            {
                Eq = eq,
                Inv = inv,
                Title = eq.Title ?? "—",
                ListSecondLine = BuildEquipmentSecondaryLine(eq, inv)
            };
        }

        private string BuildEquipmentSecondaryLine(Equipment eq, Inventory? inv)
        {
            var parts = new List<string> { GetInventoryDisplay(eq, inv) };
            var responsible = inv?.Employer?.FullName;
            if (!string.IsNullOrWhiteSpace(responsible))
                parts.Add(responsible);
            if (!string.IsNullOrWhiteSpace(inv?.Status))
                parts.Add(inv.Status);
            return string.Join("  •  ", parts.Where(part => !string.IsNullOrWhiteSpace(part)));
        }

        private string GetInventoryDisplay(Equipment eq, Inventory? inv)
        {
            if (inv != null)
                return $"{GetString("InventoryNumber")} {inv.InventoryNumber.ToString(CultureInfo.InvariantCulture)}";

            if (!string.IsNullOrWhiteSpace(eq.InventoryNumber))
                return $"{GetString("InventoryNumber")} {eq.InventoryNumber}";

            return "—";
        }

        private string FirstNonEmpty(params string?[] values)
            => values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v)) ?? "—";

        private HashSet<int> GetAssignedEquipmentIds(string? excludingRoomId = null)
            => _layout.Floors
                .SelectMany(f => f.Rooms)
                .Where(r => r.Id != excludingRoomId)
                .SelectMany(r => r.EquipmentIds)
                .ToHashSet();

        private void NormalizeEquipmentAssignments()
        {
            var seen = new HashSet<int>();
            foreach (var room in _layout.Floors.SelectMany(f => f.Rooms))
                room.EquipmentIds = room.EquipmentIds.Where(seen.Add).ToList();
        }

        private void AssignEquipmentToRoom(int itemId, RoomData targetRoom)
        {
            foreach (var room in _layout.Floors.SelectMany(f => f.Rooms))
            {
                if (room.Id == targetRoom.Id) continue;
                room.EquipmentIds.Remove(itemId);
                if (_roomVisuals.TryGetValue(room.Id, out var roomBorder))
                    UpdateRoomVisual(roomBorder, room);
            }

            if (!targetRoom.EquipmentIds.Contains(itemId))
                targetRoom.EquipmentIds.Add(itemId);

            RefreshRoomEquipmentList();
            RefreshAvailableComboBox();
            if (_selectedBorder != null)
                UpdateRoomVisual(_selectedBorder, _selectedRoom);
            MarkDirty();
        }

        private void UpdateTransferControlsState()
        {
            bool hasOtherRooms = _selectedRoom != null && _currentFloor != null && _currentFloor.Rooms.Any(r => r.Id != _selectedRoom.Id);
            TransferRoomComboBox.IsEnabled = hasOtherRooms;
            TransferEquipmentButton.IsEnabled = hasOtherRooms && SelectedEquipment != null;
            TransferRoomHintTextBlock.Visibility = _selectedRoom != null && !hasOtherRooms
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void CancelRoomPointerState()
        {
            if (_draggingBorder != null)
                _draggingBorder.Cursor = Cursors.Hand;
            _isPendingRoomDrag = false;
            _isDraggingRoom = false;
            _draggingBorder = null;
            MapCanvas.ReleaseMouseCapture();
            MapCanvas.Cursor = _isDrawMode ? Cursors.Cross : Cursors.Arrow;
        }

        private void ClearResizeState()
        {
            _isResizingRoom = false;
            _resizeDirection = ResizeDirection.None;
            _resizingBorder = null;
            _resizeLiveBounds = Rect.Empty;
        }

        private static void ApplyRectToFrameworkElement(FrameworkElement element, Rect rect)
        {
            Canvas.SetLeft(element, rect.X);
            Canvas.SetTop(element, rect.Y);
            element.Width = rect.Width;
            element.Height = rect.Height;
        }

        private void ApplyBoundsToBorder(Border border, Rect rect)
            => ApplyRectToFrameworkElement(border, rect);

        private static double SnapValue(double value)
            => Math.Round(value / GridSize) * GridSize;

        private Point SnapPoint(Point point)
            => new(
                Math.Max(0, Math.Min(CanvasW, SnapValue(point.X))),
                Math.Max(0, Math.Min(CanvasH, SnapValue(point.Y))));

        private Rect CreateSnappedRect(Point start, Point end)
        {
            var snappedEnd = SnapPoint(end);
            return NormalizeBounds(new Rect(
                Math.Min(start.X, snappedEnd.X),
                Math.Min(start.Y, snappedEnd.Y),
                Math.Abs(snappedEnd.X - start.X),
                Math.Abs(snappedEnd.Y - start.Y)));
        }

        private Rect NormalizeBounds(Rect rect)
            => ClampBounds(rect, snapToGrid: true);

        private Rect ClampBounds(Rect rect, bool snapToGrid)
        {
            var x = snapToGrid ? SnapValue(rect.X) : rect.X;
            var y = snapToGrid ? SnapValue(rect.Y) : rect.Y;
            var width = snapToGrid ? SnapValue(rect.Width) : rect.Width;
            var height = snapToGrid ? SnapValue(rect.Height) : rect.Height;

            x = Math.Max(0, Math.Min(CanvasW - MinRoomSize, x));
            y = Math.Max(0, Math.Min(CanvasH - MinRoomSize, y));
            width = Math.Max(MinRoomSize, width);
            height = Math.Max(MinRoomSize, height);

            if (x + width > CanvasW)
                width = CanvasW - x;
            if (y + height > CanvasH)
                height = CanvasH - y;

            return new Rect(x, y, width, height);
        }

        private bool IntersectsAnyRoom(Rect candidate, string? ignoredRoomId = null)
        {
            if (_currentFloor == null) return false;

            foreach (var room in _currentFloor.Rooms)
            {
                if (room.Id == ignoredRoomId) continue;
                if (candidate.IntersectsWith(GetRoomBounds(room)))
                    return true;
            }

            return false;
        }

        private static Rect GetRoomBounds(RoomData room)
            => new(room.X, room.Y, room.Width, room.Height);

        private static Rect GetBorderBounds(Border border)
            => new(Canvas.GetLeft(border), Canvas.GetTop(border), border.Width, border.Height);

        // ═══════════════════════════════════════════════════════════════
        //  DELETE / CLEAR
        // ═══════════════════════════════════════════════════════════════

        private void DeleteRoom_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedRoom == null || _currentFloor == null) return;

            var result = MessageBox.Show(
                GetString("ConfirmDeleteRoom"), GetString("Confirm"),
                MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            _currentFloor.Rooms.Remove(_selectedRoom);
            if (_roomVisuals.TryGetValue(_selectedRoom.Id, out var border))
            {
                MapCanvas.Children.Remove(border);
                _roomVisuals.Remove(_selectedRoom.Id);
            }

            MarkDirty();
            SelectRoom(null, null);
            SnackbarService.ShowSuccess(GetString("RoomDeleted"), GetString("Success"));
        }

        private void ClearAll_Click(object sender, RoutedEventArgs e)
        {
            if (_currentFloor == null || _currentFloor.Rooms.Count == 0) return;

            var result = MessageBox.Show(
                GetString("ConfirmClearAll"), GetString("Confirm"),
                MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            // Remove only visuals belonging to current floor
            foreach (var room in _currentFloor.Rooms)
            {
                if (_roomVisuals.TryGetValue(room.Id, out var border))
                    MapCanvas.Children.Remove(border);
                _roomVisuals.Remove(room.Id);
            }
            _currentFloor.Rooms.Clear();
            MarkDirty();
            SelectRoom(null, null);
            UpdateMapEmptyState();
            SnackbarService.ShowSuccess(GetString("AllRoomsCleared"), GetString("Success"));
        }

        // ═══════════════════════════════════════════════════════════════
        //  SAVE
        // ═══════════════════════════════════════════════════════════════

        private async void SaveMap_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await RoomMapService.SaveAsync(_layout);
                MarkClean();
                SnackbarService.ShowSuccess(GetString("RoomMapSaved"), GetString("Success"));
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(GetString("AddError"), ex.Message),
                    GetString("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ═══════════════════════════════════════════════════════════════
        //  REDRAW
        // ═══════════════════════════════════════════════════════════════

        private void RedrawAll()
        {
            MapCanvas.Children.Clear();
            _roomVisuals.Clear();
            _selectedRoom = null;
            _selectedBorder = null;

            if (_currentFloor == null) { SelectRoom(null, null); return; }

            foreach (var room in _currentFloor.Rooms)
            {
                var border = CreateRoomVisual(room);
                _roomVisuals[room.Id] = border;
                MapCanvas.Children.Add(border);
            }

            SelectRoom(null, null);
            UpdateMapEmptyState();
        }

        private void CancelDrawing()
        {
            if (_previewRect != null)
            {
                MapCanvas.Children.Remove(_previewRect);
                _previewRect = null;
            }
            _isDrawing = false;
            MapCanvas.ReleaseMouseCapture();
        }

        private void UpdateMapEmptyState()
        {
            MapEmptyStateBorder.Visibility = _currentFloor == null || _currentFloor.Rooms.Count == 0
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void MarkDirty()
        {
            _isDirty = true;
            UpdateSaveState();
        }

        private void MarkClean()
        {
            _isDirty = false;
            UpdateSaveState();
        }

        private void UpdateSaveState()
        {
            SaveMapButton.IsEnabled = _isDirty;
            SaveStateTextBlock.Visibility = _isDirty ? Visibility.Visible : Visibility.Collapsed;
        }

        // ═══════════════════════════════════════════════════════════════
        //  HELPERS
        // ═══════════════════════════════════════════════════════════════

        private async Task<string?> PromptTextAsync(string title, string defaultValue)
        {
            var tb = new TextBox
            {
                Text = defaultValue,
                MinWidth = 220,
                Margin = new Thickness(0, 8, 0, 0)
            };
            tb.SelectAll();

            var dialog = new ContentDialog
            {
                Title = title,
                Content = tb,
                PrimaryButtonText = GetString("Ok"),
                CloseButtonText = GetString("Cancel"),
                DefaultButton = ContentDialogButton.Primary
            };

            dialog.PrimaryButtonClick += (d, args) =>
            {
                if (string.IsNullOrWhiteSpace(tb.Text))
                    args.Cancel = true;
            };

            tb.Loaded += (_, __) => tb.Focus();

            var result = await dialog.ShowAsync();
            return result == ContentDialogResult.Primary ? tb.Text.Trim() : null;
        }
    }
}
