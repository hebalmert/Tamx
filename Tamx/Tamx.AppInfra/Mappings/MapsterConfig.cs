using Mapster;


namespace Tamx.AppInfra.Mappings;

public static class MapsterConfig
{
    public static void RegisterMappings()
    {
        var config = TypeAdapterConfig.GlobalSettings;

        //config.NewConfig<MarkModel, MarkModel>()
        //    .Ignore(dest => dest.Corporation!)
        //    .Ignore(dest => dest.Mark!);

        //config.NewConfig<Product, Product>()
        //    .Ignore(dest => dest.Corporation!)
        //    .Ignore(dest => dest.ProductCategory!)
        //    .Ignore(dest => dest.Tax!);
    }
}