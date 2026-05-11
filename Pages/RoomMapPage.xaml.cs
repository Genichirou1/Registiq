using iNKORE.UI.WPF.Modern.Controls;
using Registiq.Entities;
using Registiq.Localization;
using Registiq.Services;
using System;
using System.Collections.Generic;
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

        // Room visual colors
        private static readonly Color RoomFill = Color.FromArgb(70, 74, 144, 217);
        private static readonly Color RoomFillSelected = Color.FromArgb(130, 74, 144, 217);
        private static readonly Color RoomStroke = Color.FromArgb(200, 74, 144, 217);
        private static readonly Color RoomStrokeSelected = Color.FromArgb(255, 30, 110, 200);
        private static readonly Color RoomFillDrop = Color.FromArgb(140, 40, 200, 100);

        // ─── State ────────────────────────────────────────────────────────
        private RoomLayout _layout = new();
        private List<Equipment> _allEquipment = new();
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
        private bool _isDraggingRoom;
        private Point _dragOffset;
        private Border _draggingBorder;

        // Equipment drag-drop
        private Equipment _draggingEquipment;
        private RoomData _sourceRoom;
        private Border _dropTargetBorder;

        // Pan (middle-mouse)
        private bool _isPanning;
        private Point _panStart;
        private double _panScrollX;
        private double _panScrollY;

        // Zoom
        private double _zoomScale = 1.0;

        // Room ID → Border
        private readonly Dictionary<string, Border> _roomVisuals = new();

        private string GetString(string key) => LocalizationManager.Instance.GetString(key);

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
            _currentFloor = _layout.Floors.OrderBy(f => f.Order).FirstOrDefault();
            RebuildFloorTabs();
            RedrawAll();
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
            RebuildFloorTabs();
            RedrawAll();
        }

        private async void RenameFloor_Click(object sender, RoutedEventArgs e)
        {
            if (_currentFloor == null) return;
            var newName = await PromptTextAsync(GetString("RenameFloor"), _currentFloor.Name);
            if (newName == null) return;

            _currentFloor.Name = newName;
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
            _drawStart = e.GetPosition(MapCanvas);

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
                var pos = e.GetPosition(MapCanvas);
                Canvas.SetLeft(_previewRect, Math.Min(pos.X, _drawStart.X));
                Canvas.SetTop(_previewRect, Math.Min(pos.Y, _drawStart.Y));
                _previewRect.Width = Math.Abs(pos.X - _drawStart.X);
                _previewRect.Height = Math.Abs(pos.Y - _drawStart.Y);
                return;
            }

            if (_isDraggingRoom && _draggingBorder != null)
            {
                var pos = e.GetPosition(MapCanvas);
                var newX = Math.Max(0, Math.Min(pos.X - _dragOffset.X, CanvasW - _draggingBorder.Width));
                var newY = Math.Max(0, Math.Min(pos.Y - _dragOffset.Y, CanvasH - _draggingBorder.Height));
                Canvas.SetLeft(_draggingBorder, newX);
                Canvas.SetTop(_draggingBorder, newY);
            }
        }

        private void Canvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            MapCanvas.ReleaseMouseCapture();

            if (_isDrawing)
            {
                _isDrawing = false;
                var pos = e.GetPosition(MapCanvas);
                var x = Math.Min(pos.X, _drawStart.X);
                var y = Math.Min(pos.Y, _drawStart.Y);
                var w = Math.Abs(pos.X - _drawStart.X);
                var h = Math.Abs(pos.Y - _drawStart.Y);

                MapCanvas.Children.Remove(_previewRect);
                _previewRect = null;

                if (w < 30 || h < 30) return;
                if (_currentFloor == null) return;

                var room = new RoomData
                {
                    Name = GetString("NewRoom"),
                    X = x,
                    Y = y,
                    Width = w,
                    Height = h
                };

                _currentFloor.Rooms.Add(room);
                var border = CreateRoomVisual(room);
                _roomVisuals[room.Id] = border;
                MapCanvas.Children.Add(border);
                SelectRoom(room, border);

                RoomNameTextBox.Focus();
                RoomNameTextBox.SelectAll();
                return;
            }

            if (_isDraggingRoom && _draggingBorder != null)
            {
                _isDraggingRoom = false;
                var room = _currentFloor?.Rooms.FirstOrDefault(r => r.Id == (string)_draggingBorder.Tag);
                if (room != null)
                {
                    room.X = Canvas.GetLeft(_draggingBorder);
                    room.Y = Canvas.GetTop(_draggingBorder);
                }
                _draggingBorder = null;
            }
        }

        private void Canvas_MouseLeave(object sender, MouseEventArgs e)
        {
            EndPan();
            if (_isDrawing)
            {
                MapCanvas.ReleaseMouseCapture();
                _isDrawing = false;
                MapCanvas.Children.Remove(_previewRect);
                _previewRect = null;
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
                Cursor = Cursors.SizeAll,
                Tag = room.Id,
                AllowDrop = true
            };

            // Equipment count badge (top-right)
            var badge = new Border
            {
                CornerRadius = new CornerRadius(8),
                Background = new SolidColorBrush(Color.FromArgb(200, 255, 255, 255)),
                Padding = new Thickness(5, 1, 5, 1),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 4, 4, 0),
                Visibility = Visibility.Collapsed
            };
            var badgeText = new TextBlock
            {
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 30, 80, 160))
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
            border.Child = grid;

            Canvas.SetLeft(border, room.X);
            Canvas.SetTop(border, room.Y);

            border.MouseLeftButtonDown += RoomBorder_MouseLeftButtonDown;
            border.MouseMove += RoomBorder_MouseMove;
            border.MouseLeftButtonUp += RoomBorder_MouseLeftButtonUp;
            border.MouseDown += Canvas_MouseDown;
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
                var eq = _allEquipment.FirstOrDefault(x => x.ItemId == id);
                if (eq == null) continue;
                panel.Children.Add(new TextBlock
                {
                    Text = $"• {eq.Title} ({eq.InventoryNumber ?? "—"})",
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

            border.Background = new SolidColorBrush(isSelected
                ? RoomFillSelected
                : Color.FromArgb(alpha, 74, 144, 217));
            border.BorderBrush = new SolidColorBrush(isSelected ? RoomStrokeSelected : RoomStroke);
            border.BorderThickness = new Thickness(isSelected ? 3 : 2);
        }

        private void RoomBorder_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var border = (Border)sender;
            var room = _currentFloor?.Rooms.FirstOrDefault(r => r.Id == (string)border.Tag);
            if (room == null) return;

            SelectRoom(room, border);

            _isDraggingRoom = true;
            _draggingBorder = border;
            _dragOffset = e.GetPosition(border);
            border.CaptureMouse();
            e.Handled = true;
        }

        private void RoomBorder_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_isDraggingRoom || _draggingBorder == null) return;
            var pos = e.GetPosition(MapCanvas);
            var newX = Math.Max(0, Math.Min(pos.X - _dragOffset.X, CanvasW - _draggingBorder.Width));
            var newY = Math.Max(0, Math.Min(pos.Y - _dragOffset.Y, CanvasH - _draggingBorder.Height));
            Canvas.SetLeft(_draggingBorder, newX);
            Canvas.SetTop(_draggingBorder, newY);
        }

        private void RoomBorder_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isDraggingRoom || _draggingBorder == null) return;
            _draggingBorder.ReleaseMouseCapture();
            _isDraggingRoom = false;

            var room = _currentFloor?.Rooms.FirstOrDefault(r => r.Id == (string)_draggingBorder.Tag);
            if (room != null)
            {
                room.X = Canvas.GetLeft(_draggingBorder);
                room.Y = Canvas.GetTop(_draggingBorder);
            }
            _draggingBorder = null;
            e.Handled = true;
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
        }

        private void RefreshRoomEquipmentList()
        {
            if (_selectedRoom == null)
            {
                RoomEquipmentListBox.ItemsSource = null;
                return;
            }

            var items = _selectedRoom.EquipmentIds
                .Select(id => _allEquipment.FirstOrDefault(e => e.ItemId == id))
                .Where(e => e != null)
                .ToList();

            RoomEquipmentListBox.ItemsSource = items;
        }

        private void RefreshAvailableComboBox()
        {
            if (_selectedRoom == null)
            {
                AvailableEquipmentComboBox.ItemsSource = null;
                return;
            }

            var assigned = _selectedRoom.EquipmentIds.ToHashSet();
            AvailableEquipmentComboBox.ItemsSource = _allEquipment
                .Where(e => !assigned.Contains(e.ItemId))
                .OrderBy(e => e.Title)
                .ToList();
            AvailableEquipmentComboBox.SelectedIndex = -1;
        }

        // ═══════════════════════════════════════════════════════════════
        //  EQUIPMENT DETAILS PANEL
        // ═══════════════════════════════════════════════════════════════

        private void RoomEquipmentListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var eq = RoomEquipmentListBox.SelectedItem as Equipment;
            if (eq == null) { HideEquipmentDetails(); return; }
            ShowEquipmentDetails(eq);
        }

        private void ShowEquipmentDetails(Equipment eq)
        {
            DetailTitle.Text = eq.Title ?? "—";
            DetailInventory.Text = eq.InventoryNumber ?? "—";
            DetailCategory.Text = eq.Category?.Name ?? "—";
            DetailPrice.Text = eq.Price.HasValue ? $"{eq.Price:N2} ₽" : "—";
            DetailAmount.Text = eq.Amount?.ToString() ?? "—";
            DetailDepartment.Text = string.IsNullOrWhiteSpace(eq.CurrentDepartment) ? "—" : eq.CurrentDepartment;
            DetailResponsible.Text = string.IsNullOrWhiteSpace(eq.CurrentResponsiblePerson) ? "—" : eq.CurrentResponsiblePerson;
            EquipmentDetailsSection.Visibility = Visibility.Visible;
        }

        private void HideEquipmentDetails()
        {
            EquipmentDetailsSection.Visibility = Visibility.Collapsed;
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

            if (!_selectedRoom.EquipmentIds.Contains(equipment.ItemId))
            {
                _selectedRoom.EquipmentIds.Add(equipment.ItemId);
                RefreshRoomEquipmentList();
                RefreshAvailableComboBox();
                UpdateRoomVisual(_selectedBorder, _selectedRoom);
                SnackbarService.ShowSuccess(GetString("EquipmentAddedToRoom"), GetString("Success"));
            }
        }

        private void RemoveEquipment_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedRoom == null) return;

            var equipment = RoomEquipmentListBox.SelectedItem as Equipment;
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
            SnackbarService.ShowSuccess(GetString("EquipmentRemovedFromRoom"), GetString("Success"));
        }

        // ═══════════════════════════════════════════════════════════════
        //  EQUIPMENT DRAG-DROP BETWEEN ROOMS
        // ═══════════════════════════════════════════════════════════════

        private void EquipmentList_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed) return;
            var equipment = RoomEquipmentListBox.SelectedItem as Equipment;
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
            border.BorderBrush = new SolidColorBrush(RoomFillDrop);
            border.BorderThickness = new Thickness(3);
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

            SnackbarService.ShowSuccess(
                $"{GetString("EquipmentMovedToRoom")} → {target.Name}",
                GetString("Success"));
        }

        private RoomData FindRoomAtPoint(Point p)
        {
            if (_currentFloor == null) return null;
            foreach (var room in _currentFloor.Rooms)
            {
                if (p.X >= room.X && p.X <= room.X + room.Width &&
                    p.Y >= room.Y && p.Y <= room.Y + room.Height)
                    return room;
            }
            return null;
        }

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
            SelectRoom(null, null);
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
                PrimaryButtonText = "OK",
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
