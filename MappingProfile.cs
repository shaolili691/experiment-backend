using AutoMapper;

public class MappingProfile : Profile
{
  public MappingProfile()
  {
    // Material 映射配置：从 source 映射到 destination
    CreateMap<Material, Material>()
        .ForMember(dest => dest.Id, opt => opt.Ignore()); // 避免覆盖主键

  // SimpleSalesOrder 映射配置
    CreateMap<SimpleSalesOrder, SimpleSalesOrder>()
        .ForMember(dest => dest.Id, opt => opt.Ignore()); // 避免覆盖主键

    // Schema 映射配置
    CreateMap<Schema, SchemaDto>()
        .ForMember(dest => dest.SpecificationId, opt => opt.MapFrom(src => src.specificationId))
        .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.name))
        .ForMember(dest => dest.Definitions, opt => opt.MapFrom(src => src.definitions));

    CreateMap<SchemaDto, Schema>()
        .ForMember(dest => dest.specificationId, opt => opt.MapFrom(src => src.SpecificationId))
        .ForMember(dest => dest.name, opt => opt.MapFrom(src => src.Name))
        .ForMember(dest => dest.definitions, opt => opt.MapFrom(src => src.Definitions));

    CreateMap<CreateSchemaRequest, Schema>()
        .ForMember(dest => dest.specificationId, opt => opt.MapFrom(src => src.SpecificationId))
        .ForMember(dest => dest.name, opt => opt.MapFrom(src => src.Name))
        .ForMember(dest => dest.definitions, opt => opt.MapFrom(src => src.Definitions))
        .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(_ => DateTime.UtcNow))
        .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(_ => DateTime.UtcNow));

    CreateMap<UpdateSchemaRequest, Schema>()
        .ForMember(dest => dest.specificationId, opt => opt.MapFrom(src => src.SpecificationId))
        .ForMember(dest => dest.name, opt => opt.MapFrom(src => src.Name))
        .ForMember(dest => dest.definitions, opt => opt.MapFrom(src => src.Definitions))
        .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(_ => DateTime.UtcNow));

    // Specification 映射配置
    CreateMap<Specification, SpecificationDto>();
    CreateMap<SpecificationDto, Specification>();

    // Gherkins 映射配置
    CreateMap<Gherkins, GherkinsDto>()
        .ForMember(dest => dest.ConvertCodesId, opt => opt.MapFrom(src => src.convertcodes_id))
        .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.name))
        .ForMember(dest => dest.Definitions, opt => opt.MapFrom(src => src.definitions));

    CreateMap<GherkinsDto, Gherkins>()
        .ForMember(dest => dest.convertcodes_id, opt => opt.MapFrom(src => src.ConvertCodesId))
        .ForMember(dest => dest.name, opt => opt.MapFrom(src => src.Name))
        .ForMember(dest => dest.definitions, opt => opt.MapFrom(src => src.Definitions));

    CreateMap<CreateGherkinsRequest, Gherkins>()
        .ForMember(dest => dest.convertcodes_id, opt => opt.MapFrom(src => src.ConvertCodesId))
        .ForMember(dest => dest.name, opt => opt.MapFrom(src => src.Name))
        .ForMember(dest => dest.definitions, opt => opt.MapFrom(src => src.Definitions))
        .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(_ => DateTime.UtcNow))
        .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(_ => DateTime.UtcNow));

    CreateMap<UpdateGherkinsRequest, Gherkins>()
        .ForMember(dest => dest.convertcodes_id, opt => opt.MapFrom(src => src.ConvertCodesId))
        .ForMember(dest => dest.name, opt => opt.MapFrom(src => src.Name))
        .ForMember(dest => dest.definitions, opt => opt.MapFrom(src => src.Definitions))
        .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(_ => DateTime.UtcNow));

    // Schema_gherkins 映射配置
    CreateMap<Schema_gherkins, SchemaGherkinsDto>()
        .ForMember(dest => dest.SpecificationId, opt => opt.MapFrom(src => src.specification_id))
        .ForMember(dest => dest.SchemaId, opt => opt.MapFrom(src => src.schema_id))
        .ForMember(dest => dest.ConvertedcodesId, opt => opt.MapFrom(src => src.convertedcodes_id))
        .ForMember(dest => dest.GherkinId, opt => opt.MapFrom(src => src.gherkin_id));

    CreateMap<SchemaGherkinsDto, Schema_gherkins>()
        .ForMember(dest => dest.specification_id, opt => opt.MapFrom(src => src.SpecificationId))
        .ForMember(dest => dest.schema_id, opt => opt.MapFrom(src => src.SchemaId))
        .ForMember(dest => dest.convertedcodes_id, opt => opt.MapFrom(src => src.ConvertedcodesId))
        .ForMember(dest => dest.gherkin_id, opt => opt.MapFrom(src => src.GherkinId));

    CreateMap<CreateSchemaGherkinsRequest, Schema_gherkins>()
        .ForMember(dest => dest.specification_id, opt => opt.MapFrom(src => src.SpecificationId))
        .ForMember(dest => dest.schema_id, opt => opt.MapFrom(src => src.SchemaId))
        .ForMember(dest => dest.convertedcodes_id, opt => opt.MapFrom(src => src.ConvertedcodesId))
        .ForMember(dest => dest.gherkin_id, opt => opt.MapFrom(src => src.GherkinId))
        .ForMember(dest => dest.MatchedAt, opt => opt.MapFrom(_ => DateTime.UtcNow));

    CreateMap<UpdateSchemaGherkinsRequest, Schema_gherkins>()
        .ForMember(dest => dest.specification_id, opt => opt.MapFrom(src => src.SpecificationId))
        .ForMember(dest => dest.schema_id, opt => opt.MapFrom(src => src.SchemaId))
        .ForMember(dest => dest.convertedcodes_id, opt => opt.MapFrom(src => src.ConvertedcodesId))
        .ForMember(dest => dest.gherkin_id, opt => opt.MapFrom(src => src.GherkinId))
        .ForMember(dest => dest.MatchedAt, opt => opt.MapFrom(_ => DateTime.UtcNow));
  }
}
