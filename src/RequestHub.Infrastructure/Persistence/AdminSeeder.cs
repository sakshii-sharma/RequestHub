using RequestHub.Application.Auth;
using RequestHub.Domain.Entities;
using RequestHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace RequestHub.Infrastructure.Persistence
{
    public sealed class AdminSeeder
    {
        private const int DefaultDepartmentId = 1; // must exist in Departments

        private readonly AppDbContext _db;
        private readonly IPasswordHasher _hasher;

        public AdminSeeder(AppDbContext db, IPasswordHasher hasher)
        {
            _db = db;
            _hasher = hasher;
        }

        public async Task SeedAsync(string email, string password)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(email);
            ArgumentException.ThrowIfNullOrWhiteSpace(password);

            email = email.Trim().ToLowerInvariant();

            // 1. already there? then stop (idempotent)
            if (await _db.Users.AnyAsync(u => u.Email == email))
                return;

            // 2. find the Admin role
            var adminRole = await _db.Roles.FirstOrDefaultAsync(r => r.Name == AppRole.Admin)
                ?? throw new InvalidOperationException("Admin role not found.");

            // 3. create the user
            var now = DateTime.UtcNow;
            var user = new User
            {
                FullName = "System Admin",
                Email = email,
                PasswordHash = _hasher.Hash(password),
                DepartmentId = DefaultDepartmentId,
                CreatedAt = now,
                UpdatedAt = now,
                Roles = new List<Role> { adminRole }
            };

            // 4. save
            _db.Users.Add(user);
            await _db.SaveChangesAsync();
        }
    }
}
