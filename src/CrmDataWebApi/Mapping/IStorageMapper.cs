namespace Devpro.SalesPortal.CrmDataWebApi.Mapping
{
    public interface IStorageMapper<TDto, TEntity>
    {
        TEntity ToEntity(TDto dto);

        TDto ToDto(TEntity entity);

        List<TDto> ToDtos(List<TEntity> entities);
    }
}
