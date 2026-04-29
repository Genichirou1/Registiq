using Microsoft.EntityFrameworkCore;
using Registiq.Context;
using Registiq.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Registiq.Services
{
    public class DatabaseService : IDisposable
    {
        private readonly AppDbContext _context;

        public DatabaseService()
        {
            _context = new AppDbContext();
        }

        public DatabaseService(AppDbContext context)
        {
            _context = context;
        }

        // User operations
        public async Task<User> GetUserByUsernameAsync(string username)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
            NormalizeUserRole(user);
            return user;
        }

        public async Task<List<User>> GetAllUsersAsync()
        {
            var users = await _context.Users.OrderBy(u => u.Username).ToListAsync();
            foreach (var user in users)
            {
                NormalizeUserRole(user);
            }

            return users;
        }

        public async Task<bool> CreateUserAsync(User user, User? actingUser = null, bool isBootstrap = false)
        {
            try
            {
                user.Role = UserRoleHelper.NormalizeRole(user.Role);

                if (!isBootstrap)
                {
                    if (actingUser == null || !UserRoleHelper.CanManageUsers(actingUser) || !UserRoleHelper.CanAssignRole(actingUser, user.Role))
                    {
                        return false;
                    }
                }

                _context.Users.Add(user);
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> UserExistsAsync(string username)
        {
            return await _context.Users.AnyAsync(u => u.Username == username);
        }

        public async Task<bool> UpdateUserAsync(User updatedUser, User actingUser)
        {
            try
            {
                var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.UserId == updatedUser.UserId);
                if (existingUser == null)
                {
                    return false;
                }

                var normalizedRole = UserRoleHelper.NormalizeRole(updatedUser.Role);
                NormalizeUserRole(existingUser);

                if (!UserRoleHelper.CanEditUser(actingUser, existingUser, normalizedRole))
                {
                    return false;
                }

                bool usernameTaken = await _context.Users.AnyAsync(u => u.UserId != updatedUser.UserId && u.Username == updatedUser.Username);
                if (usernameTaken)
                {
                    return false;
                }

                existingUser.Username = updatedUser.Username;
                existingUser.Role = normalizedRole;

                if (!string.IsNullOrWhiteSpace(updatedUser.PasswordHash))
                {
                    existingUser.PasswordHash = updatedUser.PasswordHash;
                }

                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> DeleteUserAsync(int userId, User actingUser)
        {
            try
            {
                var targetUser = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
                if (targetUser == null)
                {
                    return false;
                }

                NormalizeUserRole(targetUser);

                if (!UserRoleHelper.CanDeleteUser(actingUser, targetUser))
                {
                    return false;
                }

                if (UserRoleHelper.NormalizeRole(targetUser.Role) == UserRoleHelper.Owner)
                {
                    var ownersCount = (await _context.Users.ToListAsync())
                        .Count(u => UserRoleHelper.NormalizeRole(u.Role) == UserRoleHelper.Owner);

                    if (ownersCount <= 1)
                    {
                        return false;
                    }
                }

                _context.Users.Remove(targetUser);
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task NormalizeUsersAsync()
        {
            var users = await _context.Users.ToListAsync();
            bool changed = false;

            foreach (var user in users)
            {
                var normalizedRole = UserRoleHelper.NormalizeRole(user.Role);
                if (user.Role != normalizedRole)
                {
                    user.Role = normalizedRole;
                    changed = true;
                }
            }

            if (changed)
            {
                await _context.SaveChangesAsync();
            }
        }

        // Equipment operations
        public async Task<List<Equipment>> GetAllEquipmentAsync()
        {
            return await _context.Equipment
                .Include(e => e.Category)
                .OrderBy(e => e.Title)
                .ToListAsync();
        }

        public async Task<Equipment> GetEquipmentByIdAsync(int id)
        {
            return await _context.Equipment
                .Include(e => e.Category)
                .FirstOrDefaultAsync(e => e.ItemId == id);
        }

        public async Task<bool> AddEquipmentAsync(Equipment equipment)
        {
            try
            {
                _context.Equipment.Add(equipment);
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> UpdateEquipmentAsync(Equipment equipment)
        {
            try
            {
                _context.Equipment.Update(equipment);
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> DeleteEquipmentAsync(int id)
        {
            try
            {
                var equipment = await _context.Equipment.FindAsync(id);
                if (equipment != null)
                {
                    var relatedInventories = await _context.Inventories
                        .Where(i => i.ItemId == id)
                        .ToListAsync();
                    
                    if (relatedInventories.Any())
                    {
                        return false;
                    }

                    var relatedReceipts = await _context.EquipmentReceipts
                        .Where(r => r.ItemId == id)
                        .ToListAsync();
                    
                    _context.EquipmentReceipts.RemoveRange(relatedReceipts);
                    
                    _context.Equipment.Remove(equipment);
                    await _context.SaveChangesAsync();
                    return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        // Supply operations
        public async Task<List<Supply>> GetAllSuppliesAsync()
        {
            return await _context.Supplies
                .Include(s => s.Category)
                .OrderBy(s => s.Title)
                .ToListAsync();
        }

        public async Task<Supply> GetSupplyByIdAsync(int id)
        {
            return await _context.Supplies
                .Include(s => s.Category)
                .FirstOrDefaultAsync(s => s.SuppliesId == id);
        }

        public async Task<bool> AddSupplyAsync(Supply supply)
        {
            try
            {
                _context.Supplies.Add(supply);
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> UpdateSupplyAsync(Supply supply)
        {
            try
            {
                _context.Supplies.Update(supply);
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> DeleteSupplyAsync(int id)
        {
            try
            {
                var supply = await _context.Supplies.FindAsync(id);
                if (supply != null)
                {
                    _context.Supplies.Remove(supply);
                    await _context.SaveChangesAsync();
                    return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        // Inventory operations
        public async Task<List<Inventory>> GetAllInventoryAsync()
        {
            return await _context.Inventories
                .Include(i => i.Item)
                .Include(i => i.Employer)
                .OrderBy(i => i.InventoryNumber)
                .ToListAsync();
        }

        public async Task<Inventory> GetInventoryByIdAsync(int id)
        {
            return await _context.Inventories
                .Include(i => i.Item)
                .Include(i => i.Employer)
                .FirstOrDefaultAsync(i => i.InventoryNumber == id);
        }

        public async Task<Inventory> GetInventoryByNumberAsync(int inventoryNumber)
        {
            return await _context.Inventories
                .Include(i => i.Item)
                .Include(i => i.Employer)
                .FirstOrDefaultAsync(i => i.InventoryNumber == inventoryNumber);
        }

        public async Task<Inventory> GetInventoryByEquipmentIdAsync(int equipmentId)
        {
            return await _context.Inventories
                .Include(i => i.Item)
                .Include(i => i.Employer)
                .FirstOrDefaultAsync(i => i.ItemId == equipmentId);
        }

        public async Task<bool> AddInventoryAsync(Inventory inventory)
        {
            try
            {
                _context.Inventories.Add(inventory);
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> UpdateInventoryAsync(Inventory inventory)
        {
            try
            {
                var existingInventory = await _context.Inventories.FindAsync(inventory.InventoryNumber);
                if (existingInventory != null)
                {
                    existingInventory.Status = inventory.Status;
                    existingInventory.EmployerId = inventory.EmployerId;
                    existingInventory.DateDebiting = inventory.DateDebiting;
                    existingInventory.Note = inventory.Note;
                    existingInventory.ItemId = inventory.ItemId;
                    
                    await _context.SaveChangesAsync();
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"UpdateInventoryAsync error: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> DeleteInventoryAsync(int id)
        {
            try
            {
                var inventory = await _context.Inventories.FindAsync(id);
                if (inventory != null)
                {
                    _context.Inventories.Remove(inventory);
                    await _context.SaveChangesAsync();
                    return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        public async Task<List<Employer>> GetAllEmployersAsync()
        {
            return await _context.Employers
                .Include(e => e.Inventories)
                    .ThenInclude(i => i.Item)
                .OrderBy(e => e.FullName)
                .ToListAsync();
        }

        public async Task<Employer> GetEmployerByIdAsync(int id)
        {
            return await _context.Employers.FindAsync(id);
        }

        public async Task<bool> AddEmployerAsync(Employer employer)
        {
            try
            {
                _context.Employers.Add(employer);
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> UpdateEmployerAsync(Employer employer)
        {
            try
            {
                _context.Employers.Update(employer);
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> DeleteEmployerAsync(int id)
        {
            try
            {
                var employer = await _context.Employers.FindAsync(id);
                if (employer != null)
                {
                    _context.Employers.Remove(employer);
                    await _context.SaveChangesAsync();
                    return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        public async Task<List<EquipmentCategory>> GetAllEquipmentCategoriesAsync()
        {
            return await _context.EquipmentCategories
                .OrderBy(c => c.Name)
                .ToListAsync();
        }

        public async Task<bool> AddEquipmentCategoryAsync(EquipmentCategory category)
        {
            try
            {
                _context.EquipmentCategories.Add(category);
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<List<SuppliesCategory>> GetAllSuppliesCategoriesAsync()
        {
            return await _context.SuppliesCategories
                .OrderBy(c => c.Name)
                .ToListAsync();
        }

        public async Task<bool> AddSuppliesCategoryAsync(SuppliesCategory category)
        {
            try
            {
                _context.SuppliesCategories.Add(category);
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<List<EquipmentReceipt>> GetAllEquipmentReceiptsAsync()
        {
            return await _context.EquipmentReceipts
                .Include(er => er.Item)
                .OrderByDescending(er => er.DateReceipt)
                .ToListAsync();
        }

        public async Task<EquipmentReceipt> GetEquipmentReceiptByIdAsync(int id)
        {
            return await _context.EquipmentReceipts
                .Include(er => er.Item)
                .FirstOrDefaultAsync(er => er.ReceiptId == id);
        }

        public async Task<EquipmentReceipt> GetLastReceiptForEquipmentAsync(int equipmentId)
        {
            return await _context.EquipmentReceipts
                .Where(er => er.ItemId == equipmentId)
                .OrderByDescending(er => er.DateReceipt)
                .FirstOrDefaultAsync();
        }

        public async Task<bool> AddEquipmentReceiptAsync(EquipmentReceipt receipt)
        {
            try
            {
                _context.EquipmentReceipts.Add(receipt);
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> UpdateEquipmentReceiptAsync(EquipmentReceipt receipt)
        {
            try
            {
                _context.EquipmentReceipts.Update(receipt);
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> DeleteEquipmentReceiptAsync(int id)
        {
            try
            {
                var receipt = await _context.EquipmentReceipts.FindAsync(id);
                if (receipt != null)
                {
                    _context.EquipmentReceipts.Remove(receipt);
                    await _context.SaveChangesAsync();
                    return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        // Equipment operations with duplicate check
        public async Task<Equipment> GetEquipmentByTitleAsync(string title)
        {
            return await _context.Equipment
                .Include(e => e.Category)
                .FirstOrDefaultAsync(e => e.Title == title);
        }

        public async Task<int?> AddOrUpdateEquipmentAsync(Equipment equipment)
        {
            try
            {
                var existingEquipment = await GetEquipmentByTitleAsync(equipment.Title);
                if (existingEquipment != null)
                {
                    existingEquipment.Amount = (existingEquipment.Amount ?? 0) + (equipment.Amount ?? 0);
                    existingEquipment.Price = equipment.Price; 
                    existingEquipment.DateLastReceipt = equipment.DateLastReceipt;
                    existingEquipment.CategoryId = equipment.CategoryId;
                    
                    _context.Equipment.Update(existingEquipment);
                    await _context.SaveChangesAsync();
                    return existingEquipment.ItemId;
                }
                else
                {
                    _context.Equipment.Add(equipment);
                    await _context.SaveChangesAsync();
                    return equipment.ItemId;
                }
            }
            catch
            {
                return null;
            }
        }

        // Log operations
        public async Task<bool> AddLogAsync(Log log)
        {
            try
            {
                _context.Logs.Add(log);
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<List<Log>> GetLogsAsync()
        {
            return await _context.Logs.OrderByDescending(l => l.Timestamp).ToListAsync();
        }

        // Repair operations
        public async Task<List<Repair>> GetAllRepairsAsync()
        {
            return await _context.Repairs
                .Include(r => r.InventoryNumberNavigation)
                .OrderByDescending(r => r.DateRequest)
                .ToListAsync();
        }

        public async Task<Repair> GetRepairByIdAsync(int id)
        {
            return await _context.Repairs
                .Include(r => r.InventoryNumberNavigation)
                .FirstOrDefaultAsync(r => r.RequestId == id);
        }

        public async Task<bool> AddRepairAsync(Repair repair)
        {
            try
            {
                _context.Repairs.Add(repair);
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> UpdateRepairAsync(Repair repair)
        {
            try
            {
                _context.Repairs.Update(repair);
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> DeleteRepairAsync(int id)
        {
            try
            {
                var repair = await _context.Repairs.FindAsync(id);
                if (repair != null)
                {
                    _context.Repairs.Remove(repair);
                    await _context.SaveChangesAsync();
                    return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        // Cancellation operations
        public async Task<List<Cancellation>> GetAllCancellationsAsync()
        {
            return await _context.Cancellations
                .Include(c => c.Supplies)
                .OrderByDescending(c => c.DateCancellation)
                .ToListAsync();
        }

        public async Task<List<InventoryHistory>> GetInventoryHistoryByInventoryNumberAsync(int inventoryNumber)
        {
            return await _context.InventoryHistories
                .Include(h => h.Employer)
                .Where(h => h.InventoryNumber == inventoryNumber)
                .OrderByDescending(h => h.DateChange)
                .ToListAsync();
        }

        public async Task<bool> AddInventoryHistoryAsync(InventoryHistory history)
        {
            try
            {
                _context.InventoryHistories.Add(history);
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public void Dispose()
        {
            _context?.Dispose();
        }

        private static void NormalizeUserRole(User? user)
        {
            if (user == null)
            {
                return;
            }

            user.Role = UserRoleHelper.NormalizeRole(user.Role);
        }
    }
} 
