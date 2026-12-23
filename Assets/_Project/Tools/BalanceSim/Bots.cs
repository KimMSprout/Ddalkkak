using System;
using System.Collections.Generic;
using Game.Domain;

namespace Game.BalanceSim
{
    public abstract class Bot
    {
        private const double CursorSpeed = 20; // 초당 칸

        private readonly string[] _augmentPriority;

        protected Bot(string[] augmentPriority)
        {
            _augmentPriority = augmentPriority;
        }

        public abstract RunInput Decide(RunSimulation run);

        public int ChooseAugment(IReadOnlyList<AugmentData> choices)
        {
            var best = 0;
            for (var i = 1; i < choices.Count; i++)
            {
                if (Priority(choices[i]) < Priority(choices[best])) best = i;
            }

            return best;
        }

        /// <summary>커서를 목표 쪽으로 한 틱만큼 옮긴 위치.</summary>
        protected static (double X, double Y) MoveToward(RunSimulation run, double x, double y)
        {
            var dx = x - run.CursorX;
            var dy = y - run.CursorY;
            var distance = Math.Sqrt(dx * dx + dy * dy);
            var step = CursorSpeed * RunSimulation.TickSeconds;
            return distance <= step ? (x, y) : (run.CursorX + dx / distance * step, run.CursorY + dy / distance * step);
        }

        private int Priority(AugmentData augment)
        {
            var index = Array.IndexOf(_augmentPriority, augment.id);
            return index < 0 ? int.MaxValue : index;
        }
    }

    /// <summary>초당 6회, HP가 가장 낮은 파일을 클릭한다.</summary>
    public sealed class ClickBot : Bot
    {
        private const double ClicksPerSecond = 6;
        private const double ReactionSeconds = 0.4; // 새 목표를 정하고 움직이기까지

        private RunFile _target;
        private double _reaction;
        private double _clickTimer;

        public ClickBot() : base(new[]
        {
            "critical_click", "double_click", "rapid_click", "chain_delete", "overtime",
            "overload", "popup_killer", "big_pointer", "helper_cursor", "alarm_clock"
        }) { }

        public override RunInput Decide(RunSimulation run)
        {
            _clickTimer += RunSimulation.TickSeconds;
            if (_target == null || !_target.IsAlive || run.FindClickTarget(_target.X, _target.Y) != _target)
            {
                _target = FindWeakest(run);
                _reaction = ReactionSeconds;
            }

            _reaction -= RunSimulation.TickSeconds;
            if (_target == null || _reaction > 0) return new RunInput(run.CursorX, run.CursorY, false);

            var (x, y) = MoveToward(run, _target.X, _target.Y);
            var click = _clickTimer >= 1 / ClicksPerSecond && _target.Contains(x, y);
            if (click) _clickTimer = 0;
            return new RunInput(x, y, click);
        }

        private static RunFile FindWeakest(RunSimulation run)
        {
            RunFile best = null;
            var bestDistance = 0.0;
            foreach (var file in run.Files)
            {
                if (best != null && file.Hp > best.Hp) continue;
                if (run.FindClickTarget(file.X, file.Y) != file) continue;

                var distance = Math.Pow(file.X - run.CursorX, 2) + Math.Pow(file.Y - run.CursorY, 2);
                if (best != null && file.Hp == best.Hp && distance >= bestDistance) continue;
                best = file;
                bestDistance = distance;
            }

            return best;
        }
    }

    /// <summary>클릭하지 않고 파일이 가장 몰린 곳에 커서를 둔다.</summary>
    public sealed class IdleBot : Bot
    {
        private const double RetargetSeconds = 0.5;

        private double _retargetTimer = RetargetSeconds;
        private double _x;
        private double _y;

        public IdleBot() : base(new[]
        {
            "overload", "big_pointer", "helper_cursor", "chain_delete", "overtime",
            "popup_killer", "alarm_clock", "critical_click", "double_click", "rapid_click"
        }) { }

        public override RunInput Decide(RunSimulation run)
        {
            _retargetTimer += RunSimulation.TickSeconds;
            if (_retargetTimer >= RetargetSeconds)
            {
                _retargetTimer = 0;
                FindDensest(run);
            }

            var (x, y) = MoveToward(run, _x, _y);
            return new RunInput(x, y, false);
        }

        private void FindDensest(RunSimulation run)
        {
            var radius = run.Stats[StatId.AutoRadius];
            var best = -1;
            foreach (var center in run.Files)
            {
                var count = 0;
                foreach (var file in run.Files)
                {
                    if (!file.ClickOnly && file.Overlaps(center.X, center.Y, radius)) count++;
                }

                if (count <= best) continue;
                best = count;
                _x = center.X;
                _y = center.Y;
            }
        }
    }
}
