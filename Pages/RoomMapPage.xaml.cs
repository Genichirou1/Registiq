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
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using MessageBox = iNKORE.UI.WPF.Modern.Controls.MessageBox;
using Page = iNKORE.UI.WPF.Modern.Controls.Page;

namespace Registiq.Pages
{
    public partial class RoomMapPage : Page
    {
        // Room border colors
        private static readonly Color RoomFill = Color.FromArgb(70, 74, 144, 217);
        private static readonly Color RoomFillSelected = Color.FromArgb(120, 74, 144, 217);
        private static readonly Color RoomStroke = Color.FromArgb(200, 74, 144, 217);
        private static readonly Color RoomStrokeSelected = Color.FromArgb(255, 30, 110, 200);
        private static readonly Color RoomFillDrop = Color.FromArgb(140, 40, 200, 100);

        private RoomLayout _layout = new();
        private List<Equipment> _allEquipment = new();
        private readonly DatabaseService _databaseService;

        // Selection state
        private RoomData _selectedRoom;
        private Border _selectedBorder;

        // Drawing state
        private bool _isDrawMode;
        private bool _isDrawing;
        private Point _drawStart;
        private Rectangle _previewRect;

        // Room dragging state
        private bool _isDraggingRoom;
        private Point _dragOffset;
        private Border _draggingBorder;

        // Equipment drag-drop state
        private Equipment _draggingEquipment;
        private RoomData _sourceRoom;
        private Border _dropTargetBorder;

        // Room ID → Border map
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
            RedrawAll();
        }

        // ─── Drawing Mode ────────────────────────────────────────────────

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

        // ─── Canvas Mouse Events ─────────────────────────────────────────

        private void Canvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource != MapCanvas)
                return;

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
            if (_isDrawing && _previewRect != null)
            {
                var pos = e.GetPosition(MapCanvas);
                var x = Math.Min(pos.X, _drawStart.X);
                var y = Math.Min(pos.Y, _drawStart.Y);
                var w = Math.Abs(pos.X - _drawStart.X);
                var h = Math.Abs(pos.Y - _drawStart.Y);
                Canvas.SetLeft(_previewRect, x);
                Canvas.SetTop(_previewRect, y);
                _previewRect.Width = w;
                _previewRect.Height = h;
                return;
            }

            if (_isDraggingRoom && _draggingBorder != null)
            {
                var pos = e.GetPosition(MapCanvas);
                var newX = pos.X - _dragOffset.X;
                var newY = pos.Y - _dragOffset.Y;
                newX = Math.Max(0, Math.Min(newX, MapCanvas.ActualWidth - _draggingBorder.Width));
                newY = Math.Max(0, Math.Min(newY, MapCanvas.ActualHeight - _draggingBorder.Height));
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

                if (w < 30 || h < 30)
                    return;

                var room = new RoomData
                {
                    Name = GetString("NewRoom"),
                    X = x,
                    Y = y,
                    Width = w,
                    Height = h
                };

                _layout.Rooms.Add(room);
                var border = CreateRoomVisual(room);
                _roomVisuals[room.Id] = border;
                MapCanvas.Children.Add(border);
                SelectRoom(room, border);

                // Focus the name textbox so user can rename immediately
                RoomNameTextBox.Focus();
                RoomNameTextBox.SelectAll();
            }
            else if (_isDraggingRoom && _draggingBorder != null)
            {
                _isDraggingRoom = false;
                var room = _layout.Rooms.FirstOrDefault(r => r.Id == (string)_draggingBorder.Tag);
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
            if (_isDrawing)
            {
                MapCanvas.ReleaseMouseCapture();
                _isDrawing = false;
                MapCanvas.Children.Remove(_previewRect);
                _previewRect = null;
            }
        }
        // ─── Room Border Interactions ─────────────────────────────────────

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

            var nameBlock = new TextBlock
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
                FontSize = 13,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(4)
            };

            var countBlock = new TextBlock
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                Foreground = new SolidColorBrush(Color.FromArgb(200, 255, 255, 255)),
                FontSize = 11,
                Margin = new Thickness(0, 2, 0, 0)
            };

            var stack = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            stack.Children.Add(nameBlock);
            stack.Children.Add(countBlock);
            border.Child = stack;

            Canvas.SetLeft(border, room.X);
            Canvas.SetTop(border, room.Y);

            border.MouseLeftButtonDown += RoomBorder_MouseLeftButtonDown;
            border.MouseMove += RoomBorder_MouseMove;
            border.MouseLeftButtonUp += RoomBorder_MouseLeftButtonUp;
            border.Drop += RoomBorder_Drop;
            border.DragEnter += RoomBorder_DragEnter;
            border.DragLeave += RoomBorder_DragLeave;

            UpdateRoomVisual(border, room);
            return border;
        }
        private void UpdateRoomVisual(Border border, RoomData room)
        {
            if (border.Child is not StackPanel stack) return;
            var nameBlock = stack.Children[0] as TextBlock;
            var countBlock = stack.Children[1] as TextBlock;

            nameBlock.Text = room.Name;
            int count = room.EquipmentIds.Count;
            countBlock.Text = count > 0 ? string.Format(GetString("EquipmentCount"), count) : string.Empty;

            // Intensity by count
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
            var room = _layout.Rooms.FirstOrDefault(r => r.Id == (string)border.Tag);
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
            var newX = pos.X - _dragOffset.X;
            var newY = pos.Y - _dragOffset.Y;
            newX = Math.Max(0, Math.Min(newX, MapCanvas.ActualWidth - _draggingBorder.Width));
            newY = Math.Max(0, Math.Min(newY, MapCanvas.ActualHeight - _draggingBorder.Height));
            Canvas.SetLeft(_draggingBorder, newX);
            Canvas.SetTop(_draggingBorder, newY);
        }
        private void RoomBorder_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isDraggingRoom || _draggingBorder == null) return;
            _draggingBorder.ReleaseMouseCapture();
            _isDraggingRoom = false;

            var room = _layout.Rooms.FirstOrDefault(r => r.Id == (string)_draggingBorder.Tag);
            if (room != null)
            {
                room.X = Canvas.GetLeft(_draggingBorder);
                room.Y = Canvas.GetTop(_draggingBorder);
            }
            _draggingBorder = null;
            e.Handled = true;
        }
        // ─── Selection ───────────────────────────────────────────────────

        private void SelectRoom(RoomData room, Border border)
        {
            // Deselect previous
            if (_selectedBorder != null && _selectedRoom != null)
            {
                UpdateRoomVisual(_selectedBorder, _selectedRoom);
            }

            _selectedRoom = room;
            _selectedBorder = border;

            if (room == null)
            {
                RoomInfoHeader.Text = GetString("NoRoomSelected");
                RoomDetailsPanel.Visibility = Visibility.Collapsed;
                NoRoomHintBlock.Visibility = Visibility.Visible;
                DeleteRoomButton.IsEnabled = false;
                return;
            }

            // Highlight selected
            UpdateRoomVisual(border, room);

            RoomInfoHeader.Text = room.Name;
            DeleteRoomButton.IsEnabled = true;
            RoomDetailsPanel.Visibility = Visibility.Visible;
            NoRoomHintBlock.Visibility = Visibility.Collapsed;

            // Suppress TextChanged during programmatic set
            RoomNameTextBox.TextChanged -= RoomNameTextBox_TextChanged;
            RoomNameTextBox.Text = room.Name;
            RoomNameTextBox.TextChanged += RoomNameTextBox_TextChanged;

            RefreshRoomEquipmentList();
            RefreshAvailableComboBox();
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
            var available = _allEquipment
                .Where(e => !assigned.Contains(e.ItemId))
                .OrderBy(e => e.Title)
                .ToList();

            AvailableEquipmentComboBox.ItemsSource = available;
            AvailableEquipmentComboBox.SelectedIndex = -1;
        }

        // ─── Room Name Editing ────────────────────────────────────────────

        private void RoomNameTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_selectedRoom == null) return;
            _selectedRoom.Name = RoomNameTextBox.Text;
            RoomInfoHeader.Text = _selectedRoom.Name;
            if (_selectedBorder != null)
                UpdateRoomVisual(_selectedBorder, _selectedRoom);
        }

        // ─── Equipment Add / Remove ───────────────────────────────────────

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
            RefreshRoomEquipmentList();
            RefreshAvailableComboBox();
            UpdateRoomVisual(_selectedBorder, _selectedRoom);
            SnackbarService.ShowSuccess(GetString("EquipmentRemovedFromRoom"), GetString("Success"));
        }
        // ─── Equipment Drag-Drop Between Rooms ───────────────────────────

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

            MoveEquipmentBetweenRooms(_draggingEquipment?.ItemId ?? (int)e.Data.GetData(typeof(int)), _sourceRoom, targetRoom);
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
            var room = _layout.Rooms.FirstOrDefault(r => r.Id == (string)border.Tag);
            if (room != null)
                UpdateRoomVisual(border, room);
        }

        private void RoomBorder_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(typeof(int))) return;

            var border = (Border)sender;
            var targetRoom = _layout.Rooms.FirstOrDefault(r => r.Id == (string)border.Tag);
            if (targetRoom == null || _sourceRoom == null || targetRoom.Id == _sourceRoom.Id) return;

            int itemId = (int)e.Data.GetData(typeof(int));
            MoveEquipmentBetweenRooms(itemId, _sourceRoom, targetRoom);

            _dropTargetBorder = null;
            UpdateRoomVisual(border, targetRoom);
            e.Handled = true;
        }

        private void MoveEquipmentBetweenRooms(int itemId, RoomData source, RoomData target)
        {
            source.EquipmentIds.Remove(itemId);
            if (!target.EquipmentIds.Contains(itemId))
                target.EquipmentIds.Add(itemId);

            // Update visuals for both rooms
            if (_roomVisuals.TryGetValue(source.Id, out var srcBorder))
                UpdateRoomVisual(srcBorder, source);
            if (_roomVisuals.TryGetValue(target.Id, out var dstBorder))
                UpdateRoomVisual(dstBorder, target);

            // Refresh panel if we moved out of the selected room
            if (_selectedRoom?.Id == source.Id)
            {
                RefreshRoomEquipmentList();
                RefreshAvailableComboBox();
            }

            var targetName = target.Name;
            SnackbarService.ShowSuccess(
                string.Format("{0} → {1}", GetString("EquipmentMovedToRoom"), targetName),
                GetString("Success"));
        }

        private RoomData FindRoomAtPoint(Point p)
        {
            foreach (var room in _layout.Rooms)
            {
                if (p.X >= room.X && p.X <= room.X + room.Width &&
                    p.Y >= room.Y && p.Y <= room.Y + room.Height)
                    return room;
            }
            return null;
        }

        // ─── Delete / Clear ───────────────────────────────────────────────

        private void DeleteRoom_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedRoom == null) return;

            var result = MessageBox.Show(
                GetString("ConfirmDeleteRoom"),
                GetString("Confirm"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            _layout.Rooms.Remove(_selectedRoom);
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
            if (_layout.Rooms.Count == 0) return;

            var result = MessageBox.Show(
                GetString("ConfirmClearAll"),
                GetString("Confirm"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            MapCanvas.Children.Clear();
            _roomVisuals.Clear();
            _layout.Rooms.Clear();
            SelectRoom(null, null);
            SnackbarService.ShowSuccess(GetString("AllRoomsCleared"), GetString("Success"));
        }

        // ─── Save ─────────────────────────────────────────────────────────

        private async void SaveMap_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await RoomMapService.SaveAsync(_layout);
                SnackbarService.ShowSuccess(GetString("RoomMapSaved"), GetString("Success"));
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(GetString("AddError"), ex.Message), GetString("Error"),
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        // ─── Redraw All Rooms ─────────────────────────────────────────────

        private void RedrawAll()
        {
            MapCanvas.Children.Clear();
            _roomVisuals.Clear();
            _selectedRoom = null;
            _selectedBorder = null;

            foreach (var room in _layout.Rooms)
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
    }
}