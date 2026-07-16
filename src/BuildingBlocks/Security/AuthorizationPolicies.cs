namespace OrderProcessing.BuildingBlocks.Security;

public static class AuthorizationPolicies
{
    public const string InventoryRead = "inventory.read";

    public const string InventoryWrite = "inventory.write";

    public const string OrdersWrite = "orders.write";

    public const string PaymentsProcess = "payments.process";
}
