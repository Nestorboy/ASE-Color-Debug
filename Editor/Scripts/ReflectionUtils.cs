using System.Reflection;

namespace Nessie.ASE.Editor
{
    public static class ReflectionUtils
    {
        public const BindingFlags PUBLIC_INSTANCED = BindingFlags.Instance | BindingFlags.Public;
        public const BindingFlags PRIVATE_INSTANCED = BindingFlags.Instance | BindingFlags.NonPublic;
        public const BindingFlags PRIVATE_STATIC = BindingFlags.Static | BindingFlags.NonPublic;
        public const BindingFlags PRIVATE = PRIVATE_INSTANCED | PRIVATE_STATIC;
    }
}
