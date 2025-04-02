using System.Threading.Tasks;
using CSharpFunctionalExtensions;

namespace PoS.TransactionServices
{
	public interface IBlobClientService
	{
		Task<Result<TokenResponse>> ReadFromBlobAsync();
		Task SaveToBlobAsync(TokenResponse token);
	}
}
