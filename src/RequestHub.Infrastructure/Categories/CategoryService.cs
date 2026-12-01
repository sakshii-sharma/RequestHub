using Microsoft.EntityFrameworkCore;
using RequestHub.Application.Categories;
using RequestHub.Domain.Entities;
using RequestHub.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Text;

namespace RequestHub.Infrastructure.Categories
{
    public class CategoryService : ICategoryService
    {
        private readonly AppDbContext _db;
        public CategoryService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<IReadOnlyList<CategoryResponse>> GetAllAsync(CancellationToken cancellationToken)
        {
            var CategoryList = await _db.Categories.AsNoTracking()
                                                   .OrderBy(c => c.Name)
                                                   .Select(c => new CategoryResponse
                                                       {
                                                           Id = c.Id,
                                                           Name = c.Name,
                                                           SlaHours = c.SlaHours,
                                                           IsActive = c.IsActive,
                                                           RequiresApproval = c.RequiresApproval,
                                                           DepartmentId = c.DepartmentId,
                                                           DepartmentName = c.Department.Name
                                                       }
                                                   ).ToListAsync(cancellationToken);

            return CategoryList;
        }

        public async Task<CategoryResponse?> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            return await _db.Categories
                .AsNoTracking()
                .Where(c => c.Id == id)
                .Select(c => new CategoryResponse
                {
                    Id = c.Id,
                    Name = c.Name,
                    SlaHours = c.SlaHours,
                    IsActive = c.IsActive,
                    RequiresApproval = c.RequiresApproval,
                    DepartmentId = c.DepartmentId,
                    DepartmentName = c.Department.Name
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<CategoryResponse> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken)
        {
            Validate(request.Name, request.SlaHours);
            string departmentName = await GetDepartmentNameAsync(request.DepartmentId, cancellationToken);
            await EnsureNameIsFreeAsync(request.DepartmentId, request.Name, categoryId: null, cancellationToken);

            var now = DateTime.UtcNow;
            var category = new Category
            {
                Name = request.Name.Trim(),
                SlaHours = request.SlaHours,
                RequiresApproval = request.RequiresApproval,
                IsActive = true,
                DepartmentId = request.DepartmentId,
                CreatedAt = now,
                UpdatedAt = now
            };

            _db.Categories.Add(category);
            await _db.SaveChangesAsync(cancellationToken);

            return ToResponse(category, departmentName);
        }

        public async Task<CategoryResponse?> UpdateAsync(int id, UpdateCategoryRequest request, CancellationToken cancellationToken)
        {
            Validate(request.Name, request.SlaHours);
            var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

            if(category is null)
            {
                return null;
            }

            var departmentName = await GetDepartmentNameAsync(request.DepartmentId, cancellationToken);
            await EnsureNameIsFreeAsync(request.DepartmentId, request.Name, categoryId: id, cancellationToken);

            category.Name = request.Name.Trim();
            category.SlaHours = request.SlaHours;
            category.IsActive = request.IsActive;
            category.RequiresApproval = request.RequiresApproval;
            category.DepartmentId = request.DepartmentId;
            category.UpdatedAt = DateTime.UtcNow;

            _db.Categories.Update(category);
            await _db.SaveChangesAsync(cancellationToken);

            return ToResponse(category, departmentName);
        }



        public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
        {
            var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
            if(category is null)
            {
                return false;
            }

            bool hasRequests = await _db.ServiceRequests.AnyAsync(sr => sr.CategoryId == id, cancellationToken);

            if(hasRequests)
            {
                throw new InvalidOperationException("This category has service requests, so it cannot be deleted.");
            }

            _db.Categories.Remove(category);
            await _db.SaveChangesAsync(cancellationToken);

            return true;
        }


        // utility methods for validation and mapping

        private static void Validate(string name, int slaHours)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Name is required.");
            }
            if (slaHours <= 0)
            {
                throw new ArgumentException("Sla hours must be greater than zero.");
            }
        }

        private async Task<string> GetDepartmentNameAsync(int departmentId, CancellationToken cancellationToken)
        {
            var name = await _db.Departments
                .AsNoTracking()
                .Where(d => d.Id == departmentId)
                .Select(d => d.Name)
                .FirstOrDefaultAsync(cancellationToken);

            if (name is null)
            {
                throw new InvalidOperationException("Department was not found.");
            }

            return name;
        }

        private async Task EnsureNameIsFreeAsync(int departmentId, string name, int? categoryId, CancellationToken cancellationToken)
        {
            var taken = await _db.Categories.AnyAsync(c => c.DepartmentId == departmentId && c.Name == name.Trim() && c.Id != categoryId, cancellationToken);

            if (taken)
            {
                throw new InvalidOperationException("This department already has a category with that name.");
            }
        }

        private static CategoryResponse ToResponse(Category category, string departmentName)
        {
            return new CategoryResponse
            {
                Id = category.Id,
                Name = category.Name,
                SlaHours = category.SlaHours,
                IsActive = category.IsActive,
                RequiresApproval = category.RequiresApproval,
                DepartmentId = category.DepartmentId,
                DepartmentName = departmentName
            };
        }


    }
}
