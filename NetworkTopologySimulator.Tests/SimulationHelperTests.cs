using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DiagramDesigner.Tests
{
    [TestClass]
    public class SimulationHelperTests
    {
        [TestMethod]
        public void RunMultiHopSimulation_WithValidInputs_ReturnsPositiveMeanDelay()
        {
            // Arrange
            int customerCount = 1000;
            double arrivalRate = 0.5;
            double avgPacketSize = 1024;
            double[] serviceRates = { 1_000_000, 1_000_000 };

            // Act
            double result = SimulationHelper.RunMultiHopSimulation(
                customerCount, arrivalRate, avgPacketSize, serviceRates);

            // Assert
            Assert.IsTrue(result > 0,
                $"Expected positive mean delay, got {result}");
        }

        [TestMethod]
        public void RunMultiHopSimulation_SingleHop_ReturnsExpectedDelay()
        {
            // Arrange
            int customerCount = 500;
            double arrivalRate = 0.1;
            double avgPacketSize = 512;
            double[] serviceRates = { 2_000_000 };

            // Act
            double result = SimulationHelper.RunMultiHopSimulation(
                customerCount, arrivalRate, avgPacketSize, serviceRates);

            // Assert
            Assert.IsTrue(result > 0);
            Assert.IsTrue(result < 1000, "Single hop delay should be reasonable");
        }

        [TestMethod]
        public void RunMultiHopSimulation_MultiHop_DelayIncreasesWithHops()
        {
            // Arrange
            int customerCount = 1000;
            double arrivalRate = 0.3;
            double avgPacketSize = 1024;

            // Act
            double singleHop = SimulationHelper.RunMultiHopSimulation(
                customerCount, arrivalRate, avgPacketSize, new[] { 1_000_000.0 });
            double multiHop = SimulationHelper.RunMultiHopSimulation(
                customerCount, arrivalRate, avgPacketSize, new[] { 1_000_000.0, 1_000_000.0 });

            // Assert
            Assert.IsTrue(multiHop > singleHop,
                $"Expected multi-hop delay ({multiHop}) > single-hop delay ({singleHop})");
        }
    }
}
