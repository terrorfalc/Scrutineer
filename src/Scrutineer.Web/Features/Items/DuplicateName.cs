namespace Scrutineer.Web.Features.Items;

public static class DuplicateName
{
    public static string Message(string name) => $"This car already has an item called {name.Trim()}.";
}
