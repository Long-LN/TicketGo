using APIClient.LibraryAPIs.Models;
using Lib.Utils.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace APIClient.LibraryAPIs.IAPIClient
{
    public interface ISecurityClient
    {
        Task<string> EncryptPassword(ClientRequest.LibraryAPIs.EncryptPassword requestData);
    }
}
