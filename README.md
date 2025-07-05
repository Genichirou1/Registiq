# Registiq - Warehouse Management System

A modern, feature-rich warehouse management application built with WPF and .NET 8.0, designed to streamline inventory tracking, equipment management, and supply chain operations.

![Registiq Application](Screenshots/Screen1.png)

## 🚀 Features

### Core Functionality
- **Equipment Management**: Track equipment inventory, categories, and status
- **Employee Management**: Manage employee information and assignments
- **Supply Management**: Monitor consumables and supplies
- **Repair Tracking**: Log and track equipment repairs
- **Inventory History**: Complete audit trail of all inventory movements
- **Reports & Statistics**: Generate comprehensive reports and analytics
- **Multi-language Support**: English and Russian localization
- **Modern UI**: Beautiful Windows 11-style interface with Mica backdrop

### Advanced Features
- **User Authentication**: Secure login and registration system
- **Database Backup**: Automatic and manual backup functionality
- **Export Capabilities**: Export data to Excel format
- **Search & Filtering**: Advanced filtering and search capabilities
- **Responsive Design**: Adaptive layout for different screen sizes
- **Theme Support**: Light and dark theme options

## 📸 Screenshots

### Main Application Interface
![Main Interface](Screenshots/Screen1.png)

### Equipment Management
![Equipment Management](Screenshots/Screen2.png)

## 🛠️ Technology Stack

- **Framework**: .NET 8.0 Windows
- **UI Framework**: WPF (Windows Presentation Foundation)
- **Database**: SQLite with Entity Framework Core
- **Modern UI**: iNKORE.UI.WPF.Modern
- **Excel Export**: ClosedXML
- **Architecture**: MVVM pattern

## 📋 Prerequisites

- Windows 10/11 (version 10.0.18362.0 or higher)
- .NET 8.0 Runtime
- Minimum 4GB RAM
- 100MB free disk space

## 🚀 Installation

### Option 1: Download Release
1. Download the latest release from the releases page
2. Extract the ZIP file to your desired location
3. Run `Registiq.exe`

### Option 2: Build from Source
```bash
# Clone the repository
git clone https://github.com/yourusername/Registiq.git
cd Registiq

# Restore dependencies
dotnet restore

# Build the application
dotnet build

# Run the application
dotnet run
```

## 🎯 Getting Started

1. **First Launch**: The application will prompt you to create an admin account
2. **Login**: Use your credentials to access the system
3. **Navigation**: Use the sidebar to navigate between different sections
4. **Data Entry**: Start by adding equipment, employees, and supplies
5. **Reports**: Generate reports to analyze your inventory data

## 📁 Project Structure

```
Registiq/
├── Context/                 # Database context and configuration
├── Dialogs/                 # Modal dialogs for data entry
├── Entities/                # Data models and entities
├── Localization/            # Multi-language support
├── Pages/                   # Main application pages
├── Resources/               # Localization resources
├── Services/                # Business logic and data services
├── Windows/                 # Main application windows
└── Screenshots/             # Application screenshots
```

## 🔧 Configuration

### Database Settings
- The application uses SQLite database (`Registiq.db`)
- Automatic backup functionality available
- Database location: Application directory

### Localization
- Supported languages: English, Russian
- Language can be changed in Settings
- Default language: English

### Theme Settings
- Available themes: Mica, Acrylic, None
- Theme persistence across sessions
- Automatic theme detection

## 📊 Key Features Explained

### Equipment Management
- Add, edit, and delete equipment
- Categorize equipment by type
- Track equipment status and location
- Monitor equipment history

### Inventory Tracking
- Real-time inventory levels
- Movement history tracking
- Stock alerts and notifications
- Inventory reconciliation

### Employee Management
- Employee registration and profiles
- Equipment assignment tracking
- Employee activity history
- Role-based access control

### Supply Management
- Consumables tracking
- Supply categories
- Stock level monitoring
- Reorder point alerts

### Reporting System
- Equipment utilization reports
- Inventory status reports
- Employee activity reports
- Custom date range filtering

## 🔒 Security Features

- Password hashing for user authentication
- Role-based access control
- Session management
- Secure data storage

## 📈 Performance

- Optimized database queries
- Efficient data loading with pagination
- Responsive UI with async operations
- Memory-efficient data handling

## 🐛 Troubleshooting

### Common Issues

**Application won't start**
- Ensure .NET 8.0 Runtime is installed
- Check Windows version compatibility
- Verify file permissions

**Database errors**
- Check if `Registiq.db` file exists
- Ensure write permissions in application directory
- Try restoring from backup

**UI issues**
- Update graphics drivers
- Check Windows theme compatibility
- Restart the application

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/AmazingFeature`)
3. Commit your changes (`git commit -m 'Add some AmazingFeature'`)
4. Push to the branch (`git push origin feature/AmazingFeature`)
5. Open a Pull Request

## 📝 License

This project is licensed under the MIT License - see the [LICENSE.txt](LICENSE.txt) file for details.

## 👨‍💻 Author

**genichirou** - *Initial work*

## 🙏 Acknowledgments

- iNKORE.UI.WPF.Modern for the beautiful UI components
- Microsoft Entity Framework Core for data access
- ClosedXML for Excel export functionality
- SQLite for lightweight database solution

## 📞 Support

If you encounter any issues or have questions:
- Create an issue on GitHub
- Check the troubleshooting section
- Review the documentation

---

**Registiq** - Streamlining warehouse management with modern technology and intuitive design.