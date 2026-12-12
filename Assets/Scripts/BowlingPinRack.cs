using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PinPop
{
    internal sealed class BowlingPinRack
    {
        Transform root;

        public readonly List<PinTarget> Pins = new List<PinTarget>();

        public IEnumerator Build(Transform parent, int level, IPinEvents events, bool spreadWork)
        {
            if (root != null)
            {
                root.gameObject.SetActive(false);
                Object.Destroy(root.gameObject);
            }

            root = new GameObject("Level " + (level + 1)).transform;
            root.SetParent(parent);
            root.gameObject.SetActive(false);
            Pins.Clear();

            float sliceStarted = Time.realtimeSinceStartup;
            foreach (var placement in PinPopLayouts.Build(level))
            {
                var pinObject = new GameObject("Pin " + Art.Names[placement.Color]);
                pinObject.transform.SetParent(root);
                pinObject.transform.position = placement.Position;
                var pin = pinObject.AddComponent<PinTarget>();
                pin.Setup(events, placement.Color);
                Pins.Add(pin);
                if (spreadWork && Time.realtimeSinceStartup - sliceStarted > .004f)
                {
                    yield return null;
                    sliceStarted = Time.realtimeSinceStartup;
                }
            }
        }

        public void SetVisible(bool visible)
        {
            if (root != null) root.gameObject.SetActive(visible);
        }
    }
}
