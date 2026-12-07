using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrivacyCheck.Domain.Enums
{
    public enum AnalyzedPageStatus
    {
        Pending,
        Processing,
        Completed,
        Failed,
        Skipped
    }
}
