using Bolt.Contracts.Commands;
using NServiceBus;
using System.Threading.Tasks;

namespace Bolt.Handlers
{
    //internal class BoltRejectOrderHandler : IHandleMessages<BoltRejectOrderHandler>
    //{
    //    private readonly BoltService _boltService;

    //    public BoltRejectOrderHandler(BoltService boltService)
    //    {
    //        _boltService = boltService;
    //    }

    //    public Task Handle(BoltRejectOrder message, IMessageHandlerContext context)
    //    {
    //        _boltService.RejectOrder();
    //        return Task.CompletedTask;
    //    }
    //}
}
