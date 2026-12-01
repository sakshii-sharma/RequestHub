using System;
using System.Collections.Generic;
using System.Text;

namespace RequestHub.Application.Categories
{
    public interface ICategoryService
    {
        public Task<IReadOnlyList<CategoryResponse>> GetAllAsync(CancellationToken cancellationToken);
        public Task<CategoryResponse?> GetByIdAsync(int id, CancellationToken cancellationToken);
        public Task<CategoryResponse>  CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken);
        public Task<CategoryResponse?> UpdateAsync(int id, UpdateCategoryRequest request, CancellationToken cancellationToken);
        public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);
    }
}
