// 除夕桌面 CnyDesk —— 画得慢就一级一级降，闲下来再升回去。Windows 和 Mac 用同一份规则。C# 5 语法。
using System;

namespace CnyDesk
{
    // 先降清晰度（只有 Mac 有这一级：2 倍 → 1.5 倍，烟花的光本来就是柔的），再少画点光和火星，最后改成稳定 30 帧。
    // 升回去靠“试”：有的电脑降了也只快一点点，光看现在一帧几毫秒，判断不出原样画不画得动。
    // 试了又撑不住就退回来，下次隔久一倍再试（15 秒、30 秒……最多 8 分钟），免得忽明忽暗、忽清忽糊
    public class Pace
    {
        class Gear
        {
            const float First = 15, Longest = 480;
            public bool On; int votes; double on, off = 60; float wait = First;
            // slow = 这一帧太慢，连着 n1 帧就降；calm = 这一帧很轻松，连着 n2 帧、而且降了够久，就试着升
            public void Step(double sec, bool slow, int n1, bool calm, int n2)
            {
                if (!On)
                {
                    off += sec; if (off > 60) wait = First;      // 原样稳稳画了一分钟：之前那次慢只是一时的
                    votes = slow ? votes + 1 : 0; if (votes > n1) { if (off < 20) wait = Math.Min(Longest, wait * 2); On = true; votes = 0; on = 0; }
                }
                else { on += sec; votes = calm ? votes + 1 : 0; if (votes > n2 && on > wait) { On = false; votes = 0; off = 0; } }
            }
        }
        const float Calm = 7;
        readonly bool sharp; readonly Gear lo = new Gear(), lite = new Gear(), cap = new Gear(); int warm;
        public double Ms; public bool Lo { get { return lo.On; } } public bool Lite { get { return lite.On; } } public bool Cap { get { return cap.On; } }
        public Pace(bool sharp) { this.sharp = sharp; }      // sharp = 有没有“降清晰度”这一级

        // ms = 这一帧画了几毫秒；d = 1 是 60 帧，2 是 30 帧（每帧有两倍的时间）
        public void Took(double ms, int d)
        {
            if (warm < 40) { warm++; return; }      // 刚启动那几十帧包括现场编译代码，慢是正常的，不算数
            Ms = Ms <= 0 ? ms : Ms * .9 + ms * .1; double sec = d / 60.0;
            if (sharp) lo.Step(sec, Ms > 8 * d, 12, !Lite && !Cap && Ms < Calm * d, 240);
            lite.Step(sec, (Lo || !sharp) && Ms > (sharp ? 10 : 9) * d, 30, !Cap && Ms < Calm * d, 400);
            cap.Step(sec, Lite && d == 1 && Ms > 14, 30, Ms < 10, 400);
        }
    }
}
