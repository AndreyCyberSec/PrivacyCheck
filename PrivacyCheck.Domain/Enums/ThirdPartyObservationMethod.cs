using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrivacyCheck.Domain.Enums
{
    public enum ThirdPartyObservationMethod
    {
        Script,
        NetworkRequest,
        Iframe,
        ExternalLink,
        HttpHeader
    }
}
