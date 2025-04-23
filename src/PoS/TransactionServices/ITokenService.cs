using System;
using System.Threading.Tasks;
using CSharpFunctionalExtensions;

namespace PoS.TransactionServices
{
	public interface ITokenService
	{
		Task<TokenResponse> ValidateOrRefreshTokenAsync();
		Task<TokenResponse> GetTokenBlob();
	}
}
