namespace VisionCareCore.Shared.Domain.Repositories;

/// <summary>
/// Los repositorios solo registran los cambios; se guardan juntos con IUnitOfWork.CompleteAsync.
/// </summary>
public interface IBaseRepository<TEntity>
{
    Task AddAsync(TEntity entity);

    Task<TEntity?> FindByIdAsync(Guid id);

    void Update(TEntity entity);

    void Remove(TEntity entity);

    Task<IEnumerable<TEntity>> ListAsync();
}