using UnityEngine;

namespace Pyramidiot
{
    /// <summary>Un crocodile gentil qui fait le bac : on traverse le Nil sur son dos. À poser sur une MovingPlatform.</summary>
    public class Crocodile : MonoBehaviour
    {
        Transform model, jaw;
        readonly Transform[] tail = new Transform[5];
        float side = 1, lastX, phase;

        void Start()
        {
            phase = transform.position.x;
            lastX = transform.position.x;
            Material skin = Shape.Mat(Shape.Hex("#5DAA4E"), .45f), dark = Shape.Mat(Shape.Hex("#3E8340"), .4f), belly = Shape.Mat(Shape.Hex("#D9E39A"), .3f), white = Shape.Mat(Color.white, .7f);
            model = Shape.Group(transform, "Croco");
            Shape.Ball(model, skin, new Vector3(-.1f, -.62f, 0), new Vector3(4.7f, 1.25f, 2.3f));
            Shape.Ball(model, belly, new Vector3(0, -.85f, 0), new Vector3(4.4f, 1.0f, 2.1f));
            // le dos est plat : on marche dessus
            Shape.Add(model, MeshKit.Block(new Vector3(3.7f, .26f, 1.7f), .12f, 2), dark, new Vector3(-.1f, -.13f, 0), Vector3.one);
            for (int i = 0; i < 6; i++)
                for (int s = -1; s <= 1; s += 2)
                    Shape.Add(model, MeshKit.Cone, dark, new Vector3(-1.75f + i * .66f, -.2f, s * .82f), new Vector3(.4f, .42f, .26f), new Vector3(s * 24, 0, 0));
            var head = Shape.Group(model, "Tete", new Vector3(2.45f, -.42f, 0));
            Shape.Ball(head, skin, new Vector3(0, 0, 0), new Vector3(1.5f, .95f, 1.5f));
            Shape.Ball(head, skin, new Vector3(1, -.02f, 0), new Vector3(1.9f, .48f, 1.05f));
            for (int s = -1; s <= 1; s += 2)
            {
                Shape.Ball(head, skin, new Vector3(.12f, .42f, s * .36f), .5f);
                Shape.Ball(head, white, new Vector3(.24f, .5f, s * .4f), .36f);
                Shape.Ball(head, Shape.Mat(new Color(.05f, .04f, .06f), .9f), new Vector3(.37f, .52f, s * .42f), .19f);
                Shape.Ball(head, dark, new Vector3(1.78f, .2f, s * .2f), .16f);
                for (int i = 0; i < 4; i++) Shape.Add(head, MeshKit.Cone, white, new Vector3(.75f + i * .3f, -.12f, s * (.5f - i * .05f)), new Vector3(.13f, .22f, .13f), new Vector3(180, 0, 0));
            }
            jaw = Shape.Group(head, "Machoire", new Vector3(.2f, -.2f, 0));
            Shape.Ball(jaw, belly, new Vector3(.8f, -.05f, 0), new Vector3(1.8f, .3f, .95f));
            var parent = Shape.Group(model, "Queue", new Vector3(-2.2f, -.55f, 0));
            for (int i = 0; i < 5; i++)
            {
                tail[i] = Shape.Group(parent, "Bout", i == 0 ? Vector3.zero : new Vector3(-.55f, 0, 0));
                float w = 1 - i * .16f;
                Shape.Ball(tail[i], skin, new Vector3(-.25f, 0, 0), new Vector3(.95f, .7f * w, 1.05f * w));
                Shape.Add(tail[i], MeshKit.Cone, dark, new Vector3(-.25f, .22f * w, 0), new Vector3(.4f, .4f * w, .2f));
                parent = tail[i];
            }
        }

        void Update()
        {
            float v = transform.position.x - lastX;
            lastX = transform.position.x;
            if (Mathf.Abs(v) > .002f) side = Mathf.Sign(v);
            float yaw = Mathf.MoveTowardsAngle(model.localEulerAngles.y, side > 0 ? 0 : 180, 200 * Time.deltaTime);
            model.localRotation = Quaternion.Euler(0, yaw, Mathf.Sin(Time.time * 1.7f + phase) * 1.2f);
            for (int i = 0; i < 5; i++) tail[i].localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 3 - i * .8f + phase) * 13, 0);
            jaw.localRotation = Quaternion.Euler(0, 0, -Mathf.Max(0, Mathf.Sin(Time.time * .9f + phase) - .55f) * 40);
            if (Random.value < Time.deltaTime * 1.2f) Fx.Burst(transform.position + new Vector3(Random.Range(-2f, 2f), -.6f, -1.2f), new Color(.8f, .95f, 1, .6f), 4, 1.5f, .3f, .7f, .2f, false);
        }
    }
}
