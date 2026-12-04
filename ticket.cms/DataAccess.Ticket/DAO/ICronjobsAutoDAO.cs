using DataAccess.Ticket.DTO;
using System.Collections.Generic;

namespace DataAccess.Ticket.DAO
{
    public interface ICronjobsAutoDAO
    {
        BaseActionResponse CMSStatusAutoUpdate();
        BaseActionResponse AutoRefund();
        void UnlockExpired();
        void SyncDWH();
    }
}
