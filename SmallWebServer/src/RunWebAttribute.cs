namespace SmallWebServer
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public class RunWebAttribute : Attribute
    {
        public RunWebAttribute() { }
    }
}
