using System;
using System.Linq;
using Chatan.Board;
using Chatan.Core;
using NUnit.Framework;

namespace Chatan.Tests
{
    /// <summary>Unit tests for <see cref="PortType"/> and <see cref="PortInfo"/>.</summary>
    public class PortTypeTests
    {
        [TestCase(PortType.None, 4)]
        [TestCase(PortType.Generic, 3)]
        [TestCase(PortType.Wood, 2)]
        [TestCase(PortType.Brick, 2)]
        [TestCase(PortType.Wool, 2)]
        [TestCase(PortType.Grain, 2)]
        [TestCase(PortType.Ore, 2)]
        public void Ratio_IsFourWithoutPortThreeForGenericTwoForSpecific(PortType port, int expected)
        {
            Assert.AreEqual(expected, PortInfo.Ratio(port));
        }

        [TestCase(PortType.Wood, ResourceType.Wood)]
        [TestCase(PortType.Brick, ResourceType.Brick)]
        [TestCase(PortType.Wool, ResourceType.Wool)]
        [TestCase(PortType.Grain, ResourceType.Grain)]
        [TestCase(PortType.Ore, ResourceType.Ore)]
        public void SpecificPorts_AreForTheirResource(PortType port, ResourceType expected)
        {
            Assert.AreEqual(expected, PortInfo.Resource(port));
        }

        [TestCase(PortType.None)]
        [TestCase(PortType.Generic)]
        public void NoneAndGeneric_AreNotForAResource(PortType port)
        {
            Assert.IsNull(PortInfo.Resource(port));
        }

        [Test]
        public void EveryResource_HasExactlyOneSpecificPort()
        {
            var resources = Enum.GetValues(typeof(PortType))
                .Cast<PortType>()
                .Select(PortInfo.Resource)
                .Where(r => r.HasValue)
                .Select(r => r.Value)
                .ToList();

            CollectionAssert.AreEquivalent(ResourceBundle.AllTypes, resources);
        }

        [Test]
        public void SpecificPorts_ShareTheirResourceName()
        {
            // Keeps PortType and Claudia's ResourceType in step: Wood ↔ Wood, Ore ↔ Ore...
            foreach (ResourceType resource in ResourceBundle.AllTypes)
            {
                var port = (PortType)Enum.Parse(typeof(PortType), resource.ToString());

                Assert.AreEqual(resource, PortInfo.Resource(port));
            }
        }

        [Test]
        public void None_IsTheDefaultValue()
        {
            Assert.AreEqual(PortType.None, default(PortType));
        }

        [Test]
        public void NewEdgesAndVertices_StartWithoutPort()
        {
            var board = new BoardGraph(HexCoord.Range(new HexCoord(0, 0), 2));

            Assert.IsTrue(board.Edges.All(e => e.Port == PortType.None));
            Assert.IsTrue(board.Vertices.All(v => v.Port == PortType.None));
        }
    }
}
