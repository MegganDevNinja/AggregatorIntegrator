using System.Threading.Tasks;
using CSharpFunctionalExtensions;

namespace PoS.TransactionServices
{
	public interface ITokenService
	{
		Task<Result<TokenResponse>> ValidateOrRefreshTokenAsync();
	}
}
