PRAGMA foreign_keys = OFF;
BEGIN TRANSACTION;

DELETE FROM Logs;
DELETE FROM Users;
DELETE FROM Repair;
DELETE FROM InventoryHistory;
DELETE FROM Inventory;
DELETE FROM EquipmentReceipts;
DELETE FROM Equipment;
DELETE FROM CategoryTranslations;
DELETE FROM EquipmentCategory;
DELETE FROM Cancellation;
DELETE FROM Supplies;
DELETE FROM SuppliesCategoryTranslations;
DELETE FROM SuppliesCategory;
DELETE FROM Employers;
DELETE FROM sqlite_sequence;

INSERT INTO Users (UserID, Username, PasswordHash, Role) VALUES
    (1, 'owner', 'Q6DRcXip0myeD+mnSwtF440y8nrtiHoAilS/bgM797k=', 'Owner'),
    (2, 'admin', 'JAvlGPq9JyTdtvBO6x2llnRI1+gxwIyPqCKAn3THIKk=', 'Administrator'),
    (3, 'operator', '7G4cJSWAAuscZ9Fcf0XaeUX6TFh3j9fYj6peU+O0aY0=', 'Operator');

INSERT INTO Logs (LogID, UserID, Action, Timestamp) VALUES
    (1, 1, 'Debug seed initialized', '2026-01-10 09:00:00'),
    (2, 2, 'Equipment list reviewed', '2026-01-11 10:20:00'),
    (3, 3, 'Inventory records updated during demo session', '2026-01-12 16:45:00');

INSERT INTO Employers (EmployerID, FullName, Gender, Post) VALUES
    (1, 'Ivan Petrov', 'Male', 'System Administrator'),
    (2, 'Anna Smirnova', 'Female', 'Accountant'),
    (3, 'Dmitry Volkov', 'Male', 'Warehouse Manager'),
    (4, 'Elena Morozova', 'Female', 'HR Specialist'),
    (5, 'Sergey Lebedev', 'Male', 'Field Engineer'),
    (6, 'Natalia Orlova', 'Female', 'Office Manager');

INSERT INTO EquipmentCategory (CategoryID, Name) VALUES
    (1, 'Laptops'),
    (2, 'Monitors'),
    (3, 'Printers'),
    (4, 'Networking'),
    (5, 'Mobile Devices');

INSERT INTO CategoryTranslations (TranslationID, CategoryType, CategoryID, LanguageCode, Name) VALUES
    (1, 'Equipment', 1, 'en-US', 'Laptops'),
    (2, 'Equipment', 1, 'ru-RU', 'Ноутбуки'),
    (3, 'Equipment', 2, 'en-US', 'Monitors'),
    (4, 'Equipment', 2, 'ru-RU', 'Мониторы'),
    (5, 'Equipment', 3, 'en-US', 'Printers'),
    (6, 'Equipment', 3, 'ru-RU', 'Принтеры'),
    (7, 'Equipment', 4, 'en-US', 'Networking'),
    (8, 'Equipment', 4, 'ru-RU', 'Сетевое оборудование'),
    (9, 'Equipment', 5, 'en-US', 'Mobile Devices'),
    (10, 'Equipment', 5, 'ru-RU', 'Мобильные устройства');

INSERT INTO Equipment (ItemID, Title, Amount, Price, DateLastReceipt, CategoryID) VALUES
    (1, 'Dell Latitude 7440', 12, 145000.00, '2026-01-05 00:00:00', 1),
    (2, 'HP ProBook 450', 8, 98000.00, '2026-01-15 00:00:00', 1),
    (3, 'LG UltraFine 27', 15, 32000.00, '2026-01-20 00:00:00', 2),
    (4, 'Samsung Odyssey G5', 6, 41000.00, '2026-02-03 00:00:00', 2),
    (5, 'HP LaserJet Pro 400', 4, 67000.00, '2026-01-08 00:00:00', 3),
    (6, 'Ubiquiti UniFi Switch 24', 3, 59000.00, '2026-02-01 00:00:00', 4),
    (7, 'iPhone 15', 10, 89000.00, '2026-01-25 00:00:00', 5),
    (8, 'Samsung Galaxy Tab S9', 7, 76000.00, '2026-02-10 00:00:00', 5);

INSERT INTO EquipmentReceipts (ReceiptID, ItemID, Amount, Price, DateReceipt, Supplier, Note) VALUES
    (1, 1, 6, 145000.00, '2025-12-12 00:00:00', 'TechSupply LLC', 'Year-end laptop refresh'),
    (2, 1, 6, 145000.00, '2026-01-05 00:00:00', 'TechSupply LLC', 'Additional batch for onboarding'),
    (3, 2, 8, 98000.00, '2026-01-15 00:00:00', 'IT Market', 'Reserve devices for branches'),
    (4, 3, 10, 32000.00, '2025-12-20 00:00:00', 'Display Trade', 'Open space monitors'),
    (5, 3, 5, 32000.00, '2026-01-20 00:00:00', 'Display Trade', 'Expansion set'),
    (6, 4, 6, 41000.00, '2026-02-03 00:00:00', 'Display Trade', 'Design team monitors'),
    (7, 5, 4, 67000.00, '2026-01-08 00:00:00', 'Office Devices', 'Printer replacement'),
    (8, 6, 3, 59000.00, '2026-02-01 00:00:00', 'NetInfra', 'Network cabinet upgrade'),
    (9, 7, 10, 89000.00, '2026-01-25 00:00:00', 'Mobile Hub', 'Corporate phones'),
    (10, 8, 7, 76000.00, '2026-02-10 00:00:00', 'Mobile Hub', 'Tablets for field work');

INSERT INTO SuppliesCategory (CategoryID, Name) VALUES
    (1, 'Stationery'),
    (2, 'Printer Consumables'),
    (3, 'Cleaning'),
    (4, 'Cables and Adapters');

INSERT INTO SuppliesCategoryTranslations (TranslationID, CategoryID, LanguageCode, Name) VALUES
    (1, 1, 'en-US', 'Stationery'),
    (2, 1, 'ru-RU', 'Канцелярия'),
    (3, 2, 'en-US', 'Printer Consumables'),
    (4, 2, 'ru-RU', 'Расходники для печати'),
    (5, 3, 'en-US', 'Cleaning'),
    (6, 3, 'ru-RU', 'Средства для уборки'),
    (7, 4, 'en-US', 'Cables and Adapters'),
    (8, 4, 'ru-RU', 'Кабели и переходники');

INSERT INTO Supplies (SuppliesID, Title, Amount, DateLastReceipt, CategoryID) VALUES
    (1, 'A4 Paper пачка', 120, '2026-01-30 00:00:00', 1),
    (2, 'Blue Pens', 85, '2026-02-02 00:00:00', 1),
    (3, 'HP 26A Toner', 9, '2026-01-18 00:00:00', 2),
    (4, 'Screen Cleaner', 24, '2026-02-08 00:00:00', 3),
    (5, 'HDMI Cable 2m', 40, '2026-02-11 00:00:00', 4),
    (6, 'USB-C Dock Adapter', 18, '2026-02-12 00:00:00', 4);

INSERT INTO Cancellation (CancellationID, SuppliesID, Amount, DateCancellation, Note) VALUES
    (1, 1, 10, '2026-02-05 00:00:00', 'Issued to accounting department'),
    (2, 3, 1, '2026-02-07 00:00:00', 'Installed in printer on floor 3'),
    (3, 5, 4, '2026-02-15 00:00:00', 'Conference room cabling refresh');

INSERT INTO Inventory (InventoryNumber, ItemID, Status, EmployerID, DateDebiting, Note) VALUES
    (1, 1, 'Issued', 1, NULL, 'Primary admin workstation'),
    (2, 1, 'Issued', 3, NULL, 'Warehouse operations laptop'),
    (3, 2, 'Issued', 2, NULL, 'Finance laptop'),
    (4, 3, 'Issued', 2, NULL, 'Main accounting monitor'),
    (5, 3, 'Issued', 4, NULL, 'HR desk monitor'),
    (6, 5, 'Working', NULL, NULL, 'Shared printer in office'),
    (7, 6, 'Working', NULL, NULL, 'Installed in server rack'),
    (8, 7, 'Issued', 5, NULL, 'Corporate mobile phone'),
    (9, 8, 'In Repair', 5, NULL, 'Tablet sent for service'),
    (10, 4, 'Available', NULL, NULL, 'Spare monitor in storage'),
    (11, 1, 'Disposed', 6, '2026-01-28 00:00:00', 'Old device written off'),
    (12, 7, 'Issued', 6, NULL, 'Office manager mobile phone');

INSERT INTO InventoryHistory (HistoryID, InventoryNumber, EmployerID, DateChange, Action, Note) VALUES
    (1, 1, 1, '2026-01-06 09:00:00', 'Issued', 'Issued to Ivan Petrov'),
    (2, 2, 3, '2026-01-07 10:30:00', 'Issued', 'Issued to Dmitry Volkov'),
    (3, 3, 2, '2026-01-16 11:00:00', 'Issued', 'Issued to Anna Smirnova'),
    (4, 4, 2, '2026-01-21 12:10:00', 'Issued', 'Monitor assigned to accounting'),
    (5, 5, 4, '2026-01-22 14:00:00', 'Issued', 'Monitor assigned to HR'),
    (6, 8, 5, '2026-01-26 09:40:00', 'Issued', 'Phone assigned to field engineer'),
    (7, 9, 5, '2026-02-09 15:00:00', 'In Repair', 'Display issue found during inspection'),
    (8, 11, 6, '2026-01-28 17:20:00', 'Disposed', 'Battery health below threshold'),
    (9, 12, 6, '2026-02-12 10:00:00', 'Issued', 'Phone assigned to office manager');

INSERT INTO Repair (RequestID, InventoryNumber, DateRequest, Status, Note) VALUES
    (1, 9, '2026-02-09 15:05:00', 'In Progress', 'Tablet screen replacement'),
    (2, 11, '2026-01-20 13:15:00', 'Completed', 'Diagnostic completed before disposal');

COMMIT;
PRAGMA foreign_keys = ON;
