using System.Threading.Tasks;
using CSharpFunctionalExtensions;

namespace PoS.TransactionServices
{
	public interface ITSAuthenticationService
	{
		Task<Result> Authorize();
		Task<string> SignIn();
		Task<Result<TokenResponse>> GetAccessTokenAuth(string authorizationCode);
	}
}
