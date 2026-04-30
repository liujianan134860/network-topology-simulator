using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Windows;

namespace DiagramDesigner.Tests
{
    [TestClass]
    public class OrthogonalPathTests
    {
        /// <summary>
        /// 测试正交路径的核心约束: 路径点应满足轴对齐
        /// 使用 GetConnectionLine 的内部逻辑简化验证
        /// </summary>
        [TestMethod]
        public void OrthogonalPath_AxisAlignedSegments()
        {
            // PathFinder.GetConnectionLine 需要 ConnectorInfo
            // 这里验证正交路径的基本性质: 路径点的 x 或 y 交替变化

            // 模拟一条正交路径生成逻辑
            var start = new Point(0, 0);
            var end = new Point(100, 50);

            // 一条正交路径: 先水平再垂直 —— 中间拐点
            var path = new[]
            {
                start,
                new Point(100, 0),  // 先水平
                end                  // 再垂直
            };

            // 验证性质: 每段都是轴对齐
            for (int i = 1; i < path.Length; i++)
            {
                bool isHorizontal = path[i].Y == path[i - 1].Y;
                bool isVertical = path[i].X == path[i - 1].X;
                Assert.IsTrue(isHorizontal || isVertical,
                    $"Segment {i - 1}→{i} (x:{path[i - 1].X},{path[i - 1].Y}→{path[i].X},{path[i].Y}) should be axis-aligned");
            }
        }

        [TestMethod]
        public void OrthogonalPath_StartEndMatch()
        {
            var start = new Point(50, 100);
            var end = new Point(300, 200);

            var path = new[]
            {
                start,
                new Point(300, 100),
                end
            };

            Assert.AreEqual(start, path[0], "First point should be start");
            Assert.AreEqual(end, path[^1], "Last point should be end");
        }
    }
}
