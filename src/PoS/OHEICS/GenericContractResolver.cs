using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System.Reflection;

namespace PoS.OHEICS
{
    public class GenericContractResolver<T> : DefaultContractResolver
    {

        protected override JsonProperty CreateProperty(MemberInfo member, MemberSerialization memberSerialization)
        {
            var property = base.CreateProperty(member, memberSerialization);
            if (property.UnderlyingName == nameof(ResponseBase<T>.Body.Data))
            {
                foreach (var attribute in System.Attribute.GetCustomAttributes(typeof(T)))
                {
                    if (attribute is JsonObjectAttribute jobject)
                    {
                        property.PropertyName = jobject.Id;
                    }
                }
            }
            return property;
        }
    }
}
