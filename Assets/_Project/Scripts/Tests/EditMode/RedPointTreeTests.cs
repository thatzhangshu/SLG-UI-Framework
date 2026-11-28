using NUnit.Framework;
using SLG.Framework.RedPoints;

namespace SLG.Tests.EditMode
{
    public class RedPointTreeTests
    {
        [Test]
        public void SelfRegistrationLeavesRootDetached()
        {
            var root = new RedPointNode("root");
            root.AddChild(root);
            Assert.IsNull(root.Parent);
            Assert.IsEmpty(root.Children);
        }

        [Test]
        public void AncestorRegistrationPreservesTree()
        {
            var root = new RedPointNode("root");
            var panel = new RedPointNode("panel");
            var leaf = new RedPointNode("leaf");
            root.AddChild(panel);
            panel.AddChild(leaf);
            leaf.AddChild(root);
            Assert.IsNull(root.Parent);
            Assert.IsEmpty(leaf.Children);
            Assert.AreSame(panel, leaf.Parent);
        }

        [Test]
        public void DuplicateRegistrationCountsChildOnce()
        {
            var root = new RedPointNode("root");
            var child = new RedPointNode("child");
            root.AddChild(child);
            root.AddChild(child);
            child.SetSelfCount(3);
            child.RecalculateTotalCount();
            root.RecalculateTotalCount();
            Assert.AreEqual(3, root.TotalCount);
            Assert.AreEqual(1, root.Children.Count);
        }

        [Test]
        public void ClearingFirstChildPreservesSiblingCountAndUpdatesParentTotal()
        {
            var parent = new RedPointNode("parent");
            var first = new RedPointNode("first");
            var second = new RedPointNode("second");
            parent.AddChild(first);
            parent.AddChild(second);

            first.SetSelfCount(2);
            second.SetSelfCount(3);
            first.RecalculateTotalCount();
            second.RecalculateTotalCount();
            parent.RecalculateTotalCount();
            Assert.AreEqual(5, parent.TotalCount);
            Assert.AreEqual(3, second.TotalCount);

            first.SetSelfCount(0);
            first.RecalculateTotalCount();
            parent.RecalculateTotalCount();
            Assert.AreEqual(0, first.TotalCount);
            Assert.AreEqual(3, parent.TotalCount);
            Assert.AreEqual(3, second.TotalCount);
        }
    }
}
