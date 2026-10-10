using System;
using System.Reflection;

namespace Nessie.ASE.Editor
{
    public static class ReflectionUtils
    {
        public const BindingFlags PRIVATE_INSTANCED = BindingFlags.Instance | BindingFlags.NonPublic;
        public const BindingFlags PRIVATE_STATIC = BindingFlags.Static | BindingFlags.NonPublic;
        public const BindingFlags PRIVATE = PRIVATE_INSTANCED | PRIVATE_STATIC;

        public static T GetField<T>(object obj, string fieldName, BindingFlags flags) => GetField<T>(obj.GetType(), obj, fieldName, flags);

        public static T GetField<T>(Type type, object obj, string fieldName, BindingFlags flags)
        {
            FieldInfo fInfo = type.GetField(fieldName, flags);

            return (T)fInfo?.GetValue(obj);
        }

        public static T GetPrivateField<T>(object obj, string fieldName) => GetPrivateField<T>(obj.GetType(), obj, fieldName);

        public static T GetPrivateField<T>(Type type, object obj, string fieldName) => GetField<T>(type, obj, fieldName, PRIVATE);
    }
}
