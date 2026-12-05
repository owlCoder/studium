using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Models;

public class Evidence
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FilePath { get; set; } = string.Empty;
    public string Link { get; set; } = string.Empty;
    public DateTime AddedAt {  get; set; } = DateTime.Now;

    public bool IsLink => !string.IsNullOrEmpty(Link);
}
