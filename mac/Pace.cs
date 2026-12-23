using System;

namespace CnyDesk
{
    // 画得慢就一级一级降：先降清晰度（2 倍 → 1.5 倍，烟花的光本来就是柔的），再少画点光，最后改 30 帧。闲下来再升回去。
    // 升回高清靠“试”：有的 Mac 降了清晰度也只快一点点，光看现在一帧几毫秒，判断不出高清画不画得动。
    // 试了又撑不住就退回来，下次隔久一倍再试（15 秒、30 秒……最多 8 分钟），免得忽清忽糊
    public class Pace
    {
        const float Calm = 7, First = 15, Longest = 480;
        public bool Lo, Lite, Cap; public double Ms;
        int warm, votes, liteVotes, capVotes; double inLo, inHi = 60; float wait = First;

        // ms = 这一帧画了几毫秒；d = 1 是 60 帧，2 是 30 帧（每帧有两倍的时间）
        public void Took(double ms, int d)
        {
            if (warm < 40) { warm++; return; }      // 刚启动那几十帧包括现场编译代码，慢是正常的，不算数
            Ms = Ms <= 0 ? ms : Ms * .9 + ms * .1; double sec = d / 60.0;
            if (!Lo)
            {
                inHi += sec; if (inHi > 60) wait = First;      // 高清稳稳画了一分钟：之前那次慢只是一时的
                votes = Ms > 8 * d ? votes + 1 : 0; if (votes > 12) { if (inHi < 20) wait = Math.Min(Longest, wait * 2); Lo = true; votes = 0; inLo = 0; }
            }
            else
            {
                inLo += sec; votes = !Lite && !Cap && Ms < Calm * d ? votes + 1 : 0; if (votes > 240 && inLo > wait) { Lo = false; votes = 0; inHi = 0; }
            }
            if (!Lite) { liteVotes = Lo && Ms > 10 * d ? liteVotes + 1 : 0; if (liteVotes > 30) { Lite = true; liteVotes = 0; } }
            else { liteVotes = !Cap && Ms < Calm * d ? liteVotes + 1 : 0; if (liteVotes > 400) { Lite = false; liteVotes = 0; } }
            if (!Cap) { capVotes = Lite && d == 1 && Ms > 14 ? capVotes + 1 : 0; if (capVotes > 30) { Cap = true; capVotes = 0; } }
            else { capVotes = Ms < 9 ? capVotes + 1 : 0; if (capVotes > 400) { Cap = false; capVotes = 0; } }
        }
    }
}
