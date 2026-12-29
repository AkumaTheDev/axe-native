using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;

// After Google the browser comes back to the game by its own address, schizoaxe://
public class Return : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 50;
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string file = Path.Combine(path, "src/main/AndroidManifest.xml");
        XNamespace a = "http://schemas.android.com/apk/res/android";
        var doc = XDocument.Load(file);
        var main = doc.Descendants("activity").FirstOrDefault(x => x.Descendants("action").Any(y => (string)y.Attribute(a + "name") == "android.intent.action.MAIN"));
        if (main == null) throw new System.Exception("no main activity to come back to");
        if (main.Descendants("data").Any(d => (string)d.Attribute(a + "scheme") == Account.Scheme)) return;
        main.Add(new XElement("intent-filter",
            new XElement("action", new XAttribute(a + "name", "android.intent.action.VIEW")),
            new XElement("category", new XAttribute(a + "name", "android.intent.category.DEFAULT")),
            new XElement("category", new XAttribute(a + "name", "android.intent.category.BROWSABLE")),
            new XElement("data", new XAttribute(a + "scheme", Account.Scheme))));
        doc.Save(file);
        UnityEngine.Debug.Log("AXE the browser can come back to " + (string)main.Attribute(a + "name"));
    }
}
