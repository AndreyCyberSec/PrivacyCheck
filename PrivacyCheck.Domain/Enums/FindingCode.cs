using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrivacyCheck.Domain.Enums
{
    public enum FindingCode
    {
        PrivacyPolicyFound,
        CookiePolicyFound,
        DataCollectionIdentified,
        DataPurposeIdentified,
        DataSharingIdentified,
        DataDeletionInformationFound,
        UserRightsInformationFound,
        SecurityMechanismIdentified,
        ThirdPartyIdentified
    }
}
