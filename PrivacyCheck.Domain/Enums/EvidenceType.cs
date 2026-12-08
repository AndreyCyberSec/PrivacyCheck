using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrivacyCheck.Domain.Enums
{
    public enum EvidenceType
    {
        Text,
        Link,
        HtmlElement,
        Metadata,
        HttpHeader,
        Cookie,
        Script
    }
}
