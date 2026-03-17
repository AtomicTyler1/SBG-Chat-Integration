using System;
using System.Collections.Generic;
using System.Text;

namespace SBG_Chat_Integration;

public class ChatAction
{
    public string name { get; set; }
    public Action onChoose { get; set; }
}
