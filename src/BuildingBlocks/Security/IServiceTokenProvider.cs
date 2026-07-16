namespace OrderProcessing.BuildingBlocks.Security;

public interface IServiceTokenProvider
{
    string CreateToken(params string[] scopes);
}
