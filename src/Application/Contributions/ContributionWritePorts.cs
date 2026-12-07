using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Models;

namespace Application.Contributions;

public interface IContributionUpdater
{
    void Save(Contribution contribution);
}

public interface IContributionRemover
{
    void SaveWithdrawal(Contribution contribution);
}
