using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
namespace Stayholm.Infrastructure;
public sealed class LocalizedBindingMessages(IStringLocalizer<SharedResource> text) : IConfigureOptions<MvcOptions>
{
    public void Configure(MvcOptions options)
    {
        string Label(string field)=>text[field.Split('.').Last()].Value;
        var messages=options.ModelBindingMessageProvider;
        messages.SetValueMustNotBeNullAccessor(_=>text["InvalidForm"]);
        messages.SetValueIsInvalidAccessor(_=>text["InvalidForm"]);
        messages.SetAttemptedValueIsInvalidAccessor((_,field)=>text["InvalidField",Label(field)]);
        messages.SetUnknownValueIsInvalidAccessor(field=>text["InvalidField",Label(field)]);
        messages.SetValueMustBeANumberAccessor(field=>text["NumberRequired",Label(field)]);
        messages.SetMissingBindRequiredValueAccessor(field=>text["RequiredField",Label(field)]);
        messages.SetNonPropertyAttemptedValueIsInvalidAccessor(_=>text["InvalidForm"]);
        messages.SetNonPropertyUnknownValueIsInvalidAccessor(()=>text["InvalidForm"]);
        messages.SetNonPropertyValueMustBeANumberAccessor(()=>text["InvalidForm"]);
        options.ModelMetadataDetailsProviders.Add(new LocalizedDisplayMetadata(text));
    }
    private sealed class LocalizedDisplayMetadata(IStringLocalizer<SharedResource> labels) : IDisplayMetadataProvider
    {
        public void CreateDisplayMetadata(DisplayMetadataProviderContext context)
        {
            if(context.Key.Name!=null&&context.Key.ContainerType?.Namespace?.StartsWith("Stayholm.",StringComparison.Ordinal)==true)
                context.DisplayMetadata.DisplayName=()=>labels[context.Key.Name].Value;
        }
    }
}
