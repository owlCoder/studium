using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Common;


namespace Application.Contributions;

public interface ICreateContributionHandler
{
    Result<Guid> Handle(CreateContributionCommand command);
}
