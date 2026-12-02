#if UNITY_EDITOR
// IICT 3F builder. Put this file in an "Editor" folder, then run: Tools > IICT > Build Building
// Origin (0,0,0) = elevator shaft centre at ground level. Units = metres. X axis is mirrored vs. the web viewer (Unity is left-handed).
// Every part is a normal GameObject: edit Position / Rotation / Scale in the Inspector.
// Hierarchy: IICT_3F / (1F,2F,3F,RF,Misc) / (Wall,Floor,Ceiling,DoorLeaf,GlassOrRail,...) / part
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Globalization;
public static class IICT3FBuilder {
 static float F(string s){return float.Parse(s,CultureInfo.InvariantCulture);}
 static Material GetMat(string hex,float op,Dictionary<string,Material> d){
  string key=hex+"_"+Mathf.RoundToInt(op*100); Material m; if(d.TryGetValue(key,out m))return m;
  Shader sh=Shader.Find("Universal Render Pipeline/Lit"); bool urp=sh!=null; if(!urp)sh=Shader.Find("Standard");
  m=new Material(sh); Color c; ColorUtility.TryParseHtmlString("#"+hex,out c); c.a=op; m.color=c; if(urp)m.SetColor("_BaseColor",c);
  if(op<1f){
   if(urp){m.SetFloat("_Surface",1);m.SetFloat("_Blend",0);m.SetFloat("_ZWrite",0);m.SetInt("_SrcBlend",5);m.SetInt("_DstBlend",10);m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");}
   else{m.SetFloat("_Mode",3);m.SetInt("_SrcBlend",5);m.SetInt("_DstBlend",10);m.SetInt("_ZWrite",0);m.EnableKeyword("_ALPHABLEND_ON");}
   m.SetOverrideTag("RenderType","Transparent"); m.renderQueue=3000;
  }
  AssetDatabase.CreateAsset(m,"Assets/IICT_3F/Materials/mat_"+key+".mat"); d[key]=m; return m;}
 static Transform Sub(Transform p,string n,Dictionary<string,Transform> d){
  string k=p.name+"/"+n; Transform t; if(d.TryGetValue(k,out t))return t;
  var g=new GameObject(n); g.transform.SetParent(p,false); d[k]=g.transform; return g.transform;}
 [MenuItem("Tools/IICT/Delete 3F")]
 public static void Delete(){ foreach(var t in Resources.FindObjectsOfTypeAll<Transform>()){ if(t!=null && t.parent==null && t.gameObject.scene.IsValid() && t.name.StartsWith("IICT_3F")) Object.DestroyImmediate(t.gameObject); } }
 [MenuItem("Tools/IICT/Build 3F")]
 public static void Build(){
  var olds=new List<GameObject>(); foreach(var t in Resources.FindObjectsOfTypeAll<Transform>()){ if(t!=null && t.parent==null && t.gameObject.scene.IsValid() && t.name.StartsWith("IICT_3F")) olds.Add(t.gameObject); }
  foreach(var o in olds){ if(o!=null) Object.DestroyImmediate(o); }
  int count=0;
  AssetDatabase.DeleteAsset("Assets/IICT_3F"); AssetDatabase.CreateFolder("Assets","IICT_3F"); AssetDatabase.CreateFolder("Assets/IICT_3F","Materials"); AssetDatabase.CreateFolder("Assets/IICT_3F","Meshes");
  var root=new GameObject("IICT_3F"); root.transform.position=Vector3.zero;
  var mats=new Dictionary<string,Material>(); var subs=new Dictionary<string,Transform>();
  foreach(var line in DATA.Split('\n')){
   if(line.Length<5)continue; var a=line.Trim().Split('|');
   var par=Sub(Sub(root.transform,a[1],subs),a[2],subs); GameObject go;
   if(a[0]=="B"){
    go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.transform.SetParent(par,false);
    go.transform.localPosition=new Vector3(-F(a[4]),F(a[5]),F(a[6]));
    go.transform.localScale=new Vector3(F(a[7]),F(a[8]),F(a[9]));
    go.transform.localRotation=Quaternion.Euler(0,-F(a[10]),0);
    go.GetComponent<Renderer>().sharedMaterial=GetMat(a[11],F(a[12]),mats);
   } else {
    go=new GameObject(a[3]); go.transform.SetParent(par,false);
    go.transform.localPosition=new Vector3(-F(a[4]),F(a[5]),F(a[6]));
    var vs=new List<Vector3>(); foreach(var s in a[9].Split(';')){var q=s.Split(','); vs.Add(new Vector3(-F(q[0]),F(q[1]),F(q[2])));}
    var ts=new List<int>(); foreach(var s in a[10].Split(';')){var q=s.Split(','); ts.Add(int.Parse(q[0]));ts.Add(int.Parse(q[1]));ts.Add(int.Parse(q[2]));}
    var me=new Mesh(); me.name=a[3]; me.SetVertices(vs); me.SetTriangles(ts,0); me.RecalculateNormals(); me.RecalculateBounds();
    AssetDatabase.CreateAsset(me,"Assets/IICT_3F/Meshes/"+a[3]+".asset");
    go.AddComponent<MeshFilter>().sharedMesh=me; go.AddComponent<MeshRenderer>().sharedMaterial=GetMat(a[7],F(a[8]),mats); go.AddComponent<MeshCollider>().sharedMesh=me;
   }
   go.name=a[3]; count++;
  }
  AssetDatabase.SaveAssets(); Selection.activeGameObject=root;
  Debug.Log("IICT 3F built. parts="+count+"  script version 2026-11-19T23:31");
 }
 const string DATA=@"
B|3F|Floor|3F_Floor_001|-11.895|-0.2|-1.885|11.57|0.4|8.19|0|f0c58a|1
B|3F|Wall|3F_Wall_001|-11.895|1.7|-5.98|11.57|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_002|-11.895|1.7|2.21|11.57|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_003|-17.68|1.7|-1.885|0.15|3.4|8.19|0|e9e8e3|1
B|3F|Wall|3F_Wall_004|-6.11|1.7|-2.485|0.15|3.4|6.99|0|e9e8e3|1
B|3F|Wall|3F_Wall_005|-6.11|2.75|1.56|0.15|1.3|1.1|0|e9e8e3|1
B|3F|GlassOrRail|3F_GlassOrRail_001|-6.11|1.7|2.16|0.15|3.4|0.1|0|e9e8e3|1
B|3F|Ceiling|3F_Ceiling_001|-11.895|3.24|-1.885|11.57|0.28|8.19|0|f3ecd6|1
B|3F|Floor|3F_Floor_002|-11.895|-0.2|5.915|11.57|0.4|7.41|0|f0c58a|1
B|3F|Wall|3F_Wall_006|-11.895|1.7|2.21|11.57|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_007|-11.895|1.7|9.62|11.57|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_008|-17.68|1.7|5.915|0.15|3.4|7.41|0|e9e8e3|1
B|3F|Wall|3F_Wall_009|-6.11|1.7|4.243|0.15|3.4|4.065|0|e9e8e3|1
B|3F|Wall|3F_Wall_010|-6.11|2.75|6.825|0.15|1.3|1.1|0|e9e8e3|1
B|3F|Wall|3F_Wall_011|-6.11|1.7|8.498|0.15|3.4|2.245|0|e9e8e3|1
B|3F|Ceiling|3F_Ceiling_002|-11.895|3.24|5.915|11.57|0.28|7.41|0|f3ecd6|1
B|3F|Floor|3F_Floor_003|-11.895|-0.2|13.26|11.57|0.4|7.28|0|f0c58a|1
B|3F|Wall|3F_Wall_012|-11.895|1.7|9.62|11.57|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_013|-11.895|1.7|16.9|11.57|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_014|-17.68|1.7|13.26|0.15|3.4|7.28|0|e9e8e3|1
B|3F|Wall|3F_Wall_015|-6.11|1.7|11.718|0.15|3.4|4.195|0|e9e8e3|1
B|3F|Wall|3F_Wall_016|-6.11|2.75|14.365|0.15|1.3|1.1|0|e9e8e3|1
B|3F|Wall|3F_Wall_017|-6.11|1.7|15.908|0.15|3.4|1.985|0|e9e8e3|1
B|3F|Ceiling|3F_Ceiling_003|-11.895|3.24|13.26|11.57|0.28|7.28|0|f3ecd6|1
B|3F|Floor|3F_Floor_004|-11.895|-0.2|20.475|11.57|0.4|7.15|0|f0c58a|1
B|3F|Wall|3F_Wall_018|-11.895|1.7|16.9|11.57|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_019|-11.895|1.7|24.05|11.57|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_020|-17.68|1.7|20.475|0.15|3.4|7.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_021|-6.11|1.7|18.77|0.15|3.4|3.74|0|e9e8e3|1
B|3F|Wall|3F_Wall_022|-6.11|2.75|21.19|0.15|1.3|1.1|0|e9e8e3|1
B|3F|Wall|3F_Wall_023|-6.11|1.7|22.895|0.15|3.4|2.31|0|e9e8e3|1
B|3F|Ceiling|3F_Ceiling_004|-11.895|3.24|20.475|11.57|0.28|7.15|0|f3ecd6|1
B|3F|Floor|3F_Floor_005|-8.645|-0.2|28.6|18.07|0.4|9.1|0|f0c58a|1
B|3F|Wall|3F_Wall_024|-10.513|1.7|24.05|14.335|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_025|-2.795|2.75|24.05|1.1|1.3|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_026|-0.927|1.7|24.05|2.635|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_027|-8.645|1.7|33.15|18.07|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_028|-17.68|1.7|28.6|0.15|3.4|9.1|0|e9e8e3|1
B|3F|Wall|3F_Wall_029|0.39|1.7|28.6|0.15|3.4|9.1|0|e9e8e3|1
B|3F|Ceiling|3F_Ceiling_005|-8.645|3.24|28.6|18.07|0.28|9.1|0|f3ecd6|1
B|3F|Floor|3F_Floor_006|10.27|-0.2|-2.015|11.7|0.4|7.93|0|f0c58a|1
B|3F|Wall|3F_Wall_030|10.27|1.7|-5.98|11.7|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_031|10.27|1.7|1.95|11.7|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_032|4.42|1.7|-2.647|0.15|3.4|6.665|0|e9e8e3|1
B|3F|Wall|3F_Wall_033|4.42|2.75|1.235|0.15|1.3|1.1|0|e9e8e3|1
B|3F|Wall|3F_Wall_034|4.42|1.7|1.867|0.15|3.4|0.165|0|e9e8e3|1
B|3F|Wall|3F_Wall_035|16.12|1.7|-2.015|0.15|3.4|7.93|0|e9e8e3|1
B|3F|Ceiling|3F_Ceiling_006|10.27|3.24|-2.015|11.7|0.28|7.93|0|f3ecd6|1
B|3F|Floor|3F_Floor_007|10.27|-0.2|5.623|11.7|0.4|7.345|0|f0c58a|1
B|3F|Wall|3F_Wall_036|10.27|1.7|1.95|11.7|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_037|10.27|1.7|9.295|11.7|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_038|4.42|1.7|3.658|0.15|3.4|3.415|0|e9e8e3|1
B|3F|Wall|3F_Wall_039|4.42|2.75|5.915|0.15|1.3|1.1|0|e9e8e3|1
B|3F|Wall|3F_Wall_040|4.42|1.7|7.88|0.15|3.4|2.83|0|e9e8e3|1
B|3F|Wall|3F_Wall_041|16.12|1.7|5.623|0.15|3.4|7.345|0|e9e8e3|1
B|3F|Ceiling|3F_Ceiling_007|10.27|3.24|5.623|11.7|0.28|7.345|0|f3ecd6|1
B|3F|Floor|3F_Floor_008|10.27|-0.2|12.935|11.7|0.4|7.28|0|f0c58a|1
B|3F|Wall|3F_Wall_042|10.27|1.7|9.295|11.7|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_043|10.27|1.7|16.575|11.7|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_044|4.42|1.7|10.19|0.15|3.4|1.79|0|e9e8e3|1
B|3F|Wall|3F_Wall_045|4.42|2.75|11.635|0.15|1.3|1.1|0|e9e8e3|1
B|3F|Wall|3F_Wall_046|4.42|1.7|14.38|0.15|3.4|4.39|0|e9e8e3|1
B|3F|Wall|3F_Wall_047|16.12|1.7|12.935|0.15|3.4|7.28|0|e9e8e3|1
B|3F|Ceiling|3F_Ceiling_008|10.27|3.24|12.935|11.7|0.28|7.28|0|f3ecd6|1
B|3F|Floor|3F_Floor_009|10.27|-0.2|20.085|11.7|0.4|7.02|0|f0c58a|1
B|3F|Wall|3F_Wall_048|10.27|1.7|16.575|11.7|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_049|10.27|1.7|23.595|11.7|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_050|4.42|1.7|17.405|0.15|3.4|1.66|0|e9e8e3|1
B|3F|Wall|3F_Wall_051|4.42|2.75|18.785|0.15|1.3|1.1|0|e9e8e3|1
B|3F|Wall|3F_Wall_052|4.42|1.7|21.465|0.15|3.4|4.26|0|e9e8e3|1
B|3F|Wall|3F_Wall_053|16.12|1.7|20.085|0.15|3.4|7.02|0|e9e8e3|1
B|3F|Ceiling|3F_Ceiling_009|10.27|3.24|20.085|11.7|0.28|7.02|0|f3ecd6|1
B|3F|Floor|3F_Floor_010|13.033|-0.2|28.373|6.175|0.4|9.555|0|f0c58a|1
B|3F|Wall|3F_Wall_054|13.033|1.7|23.595|6.175|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_055|13.033|1.7|33.15|6.175|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_056|9.945|1.7|28.373|0.15|3.4|9.555|0|e9e8e3|1
B|3F|Wall|3F_Wall_057|16.12|1.7|28.373|0.15|3.4|9.555|0|e9e8e3|1
B|3F|Ceiling|3F_Ceiling_010|13.033|3.24|28.373|6.175|0.28|9.555|0|f3ecd6|1
B|3F|Floor|3F_Floor_011|-3.933|-0.2|-2.633|4.355|0.4|6.695|0|f0c58a|1
B|3F|Wall|3F_Wall_058|-3.933|1.7|-5.98|4.355|3.4|0.15|0|d98a8a|1
B|3F|Wall|3F_Wall_059|-3.933|1.7|0.715|4.355|3.4|0.15|0|d98a8a|1
B|3F|Wall|3F_Wall_060|-6.11|1.7|-2.633|0.15|3.4|6.695|0|d98a8a|1
B|3F|Wall|3F_Wall_061|-1.755|1.7|-2.633|0.15|3.4|6.695|0|d98a8a|1
B|3F|Ceiling|3F_Ceiling_011|-3.933|3.24|-2.633|4.355|0.28|6.695|0|f3ecd6|1
B|3F|Floor|3F_Floor_012|7.118|-0.2|29.738|5.655|0.4|6.825|0|f0c58a|1
B|3F|Wall|3F_Wall_062|7.118|1.7|26.325|5.655|3.4|0.15|0|d98a8a|1
B|3F|Wall|3F_Wall_063|7.118|1.7|33.15|5.655|3.4|0.15|0|d98a8a|1
B|3F|Wall|3F_Wall_064|4.29|1.7|29.738|0.15|3.4|6.825|0|d98a8a|1
B|3F|Wall|3F_Wall_065|9.945|1.7|29.738|0.15|3.4|6.825|0|d98a8a|1
B|3F|Ceiling|3F_Ceiling_012|7.118|3.24|29.738|5.655|0.28|6.825|0|f3ecd6|1
B|3F|Floor|3F_Floor_013|1.333|-0.2|-3.64|6.175|0.4|4.68|0|f3e58a|1
B|3F|Block|3F_Block_001|1.333|1.7|-3.64|6.175|3.4|4.68|0|e9dc7a|0.6
B|3F|Ceiling|3F_Ceiling_013|1.333|3.24|-3.64|6.175|0.28|4.68|0|f3ecd6|1
B|3F|Floor|3F_Floor_014|-0.845|-0.2|1.625|10.53|0.4|5.85|0|aab79a|1
B|3F|Ceiling|3F_Ceiling_014|-0.845|3.24|1.625|10.53|0.28|5.85|0|f3ecd6|1
B|3F|Floor|3F_Floor_015|-0.845|-0.2|22.848|10.53|0.4|2.405|0|aab79a|1
B|3F|Ceiling|3F_Ceiling_015|-0.845|3.24|22.848|10.53|0.28|2.405|0|f3ecd6|1
B|3F|Floor|3F_Floor_016|2.145|-0.2|28.6|3.9|0.4|9.1|0|aab79a|1
B|3F|Ceiling|3F_Ceiling_016|2.145|3.24|28.6|3.9|0.28|9.1|0|f3ecd6|1
B|3F|Floor|3F_Floor_017|7.118|-0.2|24.96|5.395|0.4|2.73|0|aab79a|1
B|3F|Ceiling|3F_Ceiling_017|7.118|3.24|24.96|5.395|0.28|2.73|0|f3ecd6|1
B|3F|Floor|3F_Floor_018|-4.907|-0.2|13.098|2.405|0.4|17.095|0|aab79a|1
B|3F|Ceiling|3F_Ceiling_018|-4.907|3.24|13.098|2.405|0.28|17.095|0|f3ecd6|1
B|3F|Floor|3F_Floor_019|3.38|-0.2|13.098|2.08|0.4|17.095|0|aab79a|1
B|3F|Ceiling|3F_Ceiling_019|3.38|3.24|13.098|2.08|0.28|17.095|0|f3ecd6|1
B|3F|Void|3F_Void_001|-0.715|0.05|13.065|6.045|0.1|17.095|0|222222|1
B|3F|Wall|3F_Wall_066|-4.777|1.7|0.715|2.665|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_067|-3.445|1.7|0|0.15|3.4|1.43|0|e9e8e3|1
B|3F|Wall|3F_Wall_068|-2.6|1.7|-0.715|1.69|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_069|-1.755|1.7|0.422|0.15|3.4|2.275|0|e9e8e3|1
B|3F|Wall|3F_Wall_070|-1.088|1.7|1.56|1.335|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_071|0.13|2.75|1.56|1.1|1.3|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_072|1.608|1.7|1.56|1.855|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_073|2.535|1.7|0.13|0.15|3.4|2.86|0|e9e8e3|1
B|3F|Wall|3F_Wall_074|3.478|1.7|-1.3|1.885|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_075|4.42|1.7|-0.307|0.15|3.4|1.985|0|e9e8e3|1
B|3F|Wall|3F_Wall_076|4.42|2.75|1.235|0.15|1.3|1.1|0|e9e8e3|1
B|3F|Wall|3F_Wall_077|4.42|1.7|3.575|0.15|3.4|3.58|0|e9e8e3|1
B|3F|Wall|3F_Wall_078|4.42|2.75|5.915|0.15|1.3|1.1|0|e9e8e3|1
B|3F|Wall|3F_Wall_079|4.42|1.7|8.775|0.15|3.4|4.62|0|e9e8e3|1
B|3F|Wall|3F_Wall_080|4.42|2.75|11.635|0.15|1.3|1.1|0|e9e8e3|1
B|3F|Wall|3F_Wall_081|4.42|1.7|15.21|0.15|3.4|6.05|0|e9e8e3|1
B|3F|Wall|3F_Wall_082|4.42|2.75|18.785|0.15|1.3|1.1|0|e9e8e3|1
B|3F|Wall|3F_Wall_083|4.42|1.7|21.465|0.15|3.4|4.26|0|e9e8e3|1
B|3F|Wall|3F_Wall_084|7.118|1.7|23.595|5.395|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_085|9.815|1.7|24.96|0.15|3.4|2.73|0|e9e8e3|1
B|3F|Wall|3F_Wall_086|6.955|1.7|26.325|5.72|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_087|4.095|1.7|29.738|0.15|3.4|6.825|0|e9e8e3|1
B|3F|Wall|3F_Wall_088|2.145|1.7|33.15|3.9|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_089|0.195|1.7|28.6|0.15|3.4|9.1|0|e9e8e3|1
B|3F|Wall|3F_Wall_090|-4.728|1.7|24.05|2.765|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_091|-2.795|2.75|24.05|1.1|1.3|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_092|-1.025|1.7|24.05|2.44|3.4|0.15|0|e9e8e3|1
B|3F|Wall|3F_Wall_093|-6.11|1.7|0.863|0.15|3.4|0.295|0|e9e8e3|1
B|3F|Wall|3F_Wall_094|-6.11|2.75|1.56|0.15|1.3|1.1|0|e9e8e3|1
B|3F|Wall|3F_Wall_095|-6.11|1.7|4.192|0.15|3.4|4.165|0|e9e8e3|1
B|3F|Wall|3F_Wall_096|-6.11|2.75|6.825|0.15|1.3|1.1|0|e9e8e3|1
B|3F|Wall|3F_Wall_097|-6.11|1.7|10.595|0.15|3.4|6.44|0|e9e8e3|1
B|3F|Wall|3F_Wall_098|-6.11|2.75|14.365|0.15|1.3|1.1|0|e9e8e3|1
B|3F|Wall|3F_Wall_099|-6.11|1.7|17.777|0.15|3.4|5.725|0|e9e8e3|1
B|3F|Wall|3F_Wall_100|-6.11|2.75|21.19|0.15|1.3|1.1|0|e9e8e3|1
B|3F|Wall|3F_Wall_101|-6.11|1.7|22.895|0.15|3.4|2.31|0|e9e8e3|1
B|3F|Block|3F_Block_002|-0.715|0.45|4.615|5.72|0.9|0.3|0|f0efec|1
B|3F|FenceBar|3F_FenceBar_001|-0.715|0.93|4.515|6.02|0.06|0.5|0|f6f4ef|1
B|3F|GlassOrRail|3F_GlassOrRail_002|-0.715|2.06|4.615|5.72|2.2|0.1|0|9fd4f2|0.3
B|3F|Void|3F_Void_002|-0.715|3.28|4.615|5.72|0.24|0.3|0|b9bcc0|1
B|3F|Block|3F_Block_003|-3.575|2.06|4.615|0.06|2.2|0.12|0|f2f2f0|1
B|3F|Block|3F_Block_004|-2.145|2.06|4.615|0.06|2.2|0.12|0|f2f2f0|1
B|3F|Block|3F_Block_005|-0.715|2.06|4.615|0.06|2.2|0.12|0|f2f2f0|1
B|3F|Block|3F_Block_006|0.715|2.06|4.615|0.06|2.2|0.12|0|f2f2f0|1
B|3F|Block|3F_Block_007|2.145|2.06|4.615|0.06|2.2|0.12|0|f2f2f0|1
B|3F|Block|3F_Block_008|-0.715|0.45|21.385|5.72|0.9|0.3|0|f0efec|1
B|3F|FenceBar|3F_FenceBar_002|-0.715|0.93|21.485|6.02|0.06|0.5|0|f6f4ef|1
B|3F|GlassOrRail|3F_GlassOrRail_003|-0.715|2.06|21.385|5.72|2.2|0.1|0|9fd4f2|0.3
B|3F|Void|3F_Void_003|-0.715|3.28|21.385|5.72|0.24|0.3|0|b9bcc0|1
B|3F|Block|3F_Block_009|-3.575|2.06|21.385|0.06|2.2|0.12|0|f2f2f0|1
B|3F|Block|3F_Block_010|-2.145|2.06|21.385|0.06|2.2|0.12|0|f2f2f0|1
B|3F|Block|3F_Block_011|-0.715|2.06|21.385|0.06|2.2|0.12|0|f2f2f0|1
B|3F|Block|3F_Block_012|0.715|2.06|21.385|0.06|2.2|0.12|0|f2f2f0|1
B|3F|Block|3F_Block_013|2.145|2.06|21.385|0.06|2.2|0.12|0|f2f2f0|1
B|3F|Block|3F_Block_014|-3.575|0.45|13|0.3|0.9|16.77|0|f0efec|1
B|3F|FenceBar|3F_FenceBar_003|-3.675|0.93|13|0.5|0.06|17.07|0|f6f4ef|1
B|3F|GlassOrRail|3F_GlassOrRail_004|-3.575|2.06|13|0.1|2.2|16.77|0|9fd4f2|0.3
B|3F|Void|3F_Void_004|-3.575|3.28|13|0.3|0.24|16.77|0|b9bcc0|1
B|3F|Block|3F_Block_015|-3.575|2.06|4.615|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_016|-3.575|2.06|6.013|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_017|-3.575|2.06|7.41|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_018|-3.575|2.06|8.808|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_019|-3.575|2.06|10.205|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_020|-3.575|2.06|11.603|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_021|-3.575|2.06|13|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_022|-3.575|2.06|14.398|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_023|-3.575|2.06|15.795|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_024|-3.575|2.06|17.192|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_025|-3.575|2.06|18.59|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_026|-3.575|2.06|19.988|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_027|-3.575|2.06|21.385|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_028|2.145|0.45|13|0.3|0.9|16.77|0|f0efec|1
B|3F|FenceBar|3F_FenceBar_004|2.245|0.93|13|0.5|0.06|17.07|0|f6f4ef|1
B|3F|GlassOrRail|3F_GlassOrRail_005|2.145|2.06|13|0.1|2.2|16.77|0|9fd4f2|0.3
B|3F|Void|3F_Void_005|2.145|3.28|13|0.3|0.24|16.77|0|b9bcc0|1
B|3F|Block|3F_Block_029|2.145|2.06|4.615|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_030|2.145|2.06|6.013|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_031|2.145|2.06|7.41|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_032|2.145|2.06|8.808|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_033|2.145|2.06|10.205|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_034|2.145|2.06|11.603|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_035|2.145|2.06|13|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_036|2.145|2.06|14.398|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_037|2.145|2.06|15.795|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_038|2.145|2.06|17.192|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_039|2.145|2.06|18.59|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_040|2.145|2.06|19.988|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_041|2.145|2.06|21.385|0.12|2.2|0.06|0|f2f2f0|1
B|3F|Block|3F_Block_042|-6.01|0.5|4.192|0.04|1|4.165|0|d9b98a|1
B|3F|FenceBar|3F_FenceBar_005|-6.02|1.025|4.192|0.06|0.05|4.165|0|8a6a45|1
B|3F|Block|3F_Block_043|-6.02|1.65|4.192|0.03|0.9|3.765|0|c9cbc8|1
B|3F|Block|3F_Block_044|-6.01|0.5|10.595|0.04|1|6.44|0|d9b98a|1
B|3F|FenceBar|3F_FenceBar_006|-6.02|1.025|10.595|0.06|0.05|6.44|0|8a6a45|1
B|3F|Block|3F_Block_045|-6.02|1.65|10.595|0.03|0.9|6.04|0|c9cbc8|1
B|3F|Block|3F_Block_046|-6.01|0.5|17.777|0.04|1|5.725|0|d9b98a|1
B|3F|FenceBar|3F_FenceBar_007|-6.02|1.025|17.777|0.06|0.05|5.725|0|8a6a45|1
B|3F|Block|3F_Block_047|-6.02|1.65|17.777|0.03|0.9|5.325|0|c9cbc8|1
B|3F|Block|3F_Block_048|4.32|0.5|3.463|0.04|1|3.805|0|d9b98a|1
B|3F|FenceBar|3F_FenceBar_008|4.33|1.025|3.463|0.06|0.05|3.805|0|8a6a45|1
B|3F|Block|3F_Block_049|4.33|1.65|3.463|0.03|0.9|3.405|0|c9cbc8|1
B|3F|Block|3F_Block_050|4.32|0.5|8.775|0.04|1|4.62|0|d9b98a|1
B|3F|FenceBar|3F_FenceBar_009|4.33|1.025|8.775|0.06|0.05|4.62|0|8a6a45|1
B|3F|Block|3F_Block_051|4.33|1.65|8.775|0.03|0.9|4.22|0|c9cbc8|1
B|3F|Block|3F_Block_052|4.32|0.5|15.21|0.04|1|6.05|0|d9b98a|1
B|3F|FenceBar|3F_FenceBar_010|4.33|1.025|15.21|0.06|0.05|6.05|0|8a6a45|1
B|3F|Block|3F_Block_053|4.33|1.65|15.21|0.03|0.9|5.65|0|c9cbc8|1
B|3F|Block|3F_Block_054|4.32|0.5|20.49|0.04|1|2.31|0|d9b98a|1
B|3F|FenceBar|3F_FenceBar_011|4.33|1.025|20.49|0.06|0.05|2.31|0|8a6a45|1
B|3F|Block|3F_Block_055|-4.81|0.915|1.155|0.78|1.83|0.72|0|f3f3f3|1
B|3F|Block|3F_Block_056|-4.81|0.975|1.515|0.74|1.45|0.03|0|2a4fa8|1
B|3F|Void|3F_Void_006|-4.81|0.15|1.525|0.7|0.14|0.03|0|1d1d1d|1
B|3F|Block|3F_Block_057|-5.78|0.425|17.55|0.5|0.85|2.2|0|bfc2c0|1
B|3F|FenceBar|3F_FenceBar_012|-5.78|0.87|17.55|0.56|0.04|2.3|0|f2f2f0|1
B|3F|Block|3F_Block_058|-5.525|0.45|16.67|0.01|0.7|0.01|0|6f7371|1
B|3F|Block|3F_Block_059|-5.525|0.45|16.89|0.01|0.7|0.01|0|6f7371|1
B|3F|Block|3F_Block_060|-5.525|0.45|17.11|0.01|0.7|0.01|0|6f7371|1
B|3F|Block|3F_Block_061|-5.525|0.45|17.33|0.01|0.7|0.01|0|6f7371|1
B|3F|Block|3F_Block_062|-5.525|0.45|17.55|0.01|0.7|0.01|0|6f7371|1
B|3F|Block|3F_Block_063|-5.525|0.45|17.77|0.01|0.7|0.01|0|6f7371|1
B|3F|Block|3F_Block_064|-5.525|0.45|17.99|0.01|0.7|0.01|0|6f7371|1
B|3F|Block|3F_Block_065|-5.525|0.45|18.21|0.01|0.7|0.01|0|6f7371|1
B|3F|Block|3F_Block_066|-5.525|0.45|18.43|0.01|0.7|0.01|0|6f7371|1
B|3F|Block|3F_Block_067|-5.81|0.425|19.89|0.5|0.85|0.9|0|b9bcc0|1
B|3F|FenceBar|3F_FenceBar_013|-5.81|0.87|19.89|0.5|0.04|0.9|0|d0d3d6|1
B|3F|DoorLeaf|3F_DoorLeaf_001|-6.56|1|1.01|0.9|2|0.05|0|8b5a2b|1
B|3F|DoorLeaf|3F_DoorLeaf_002|-6.56|1|6.275|0.9|2|0.05|0|8b5a2b|1
B|3F|DoorLeaf|3F_DoorLeaf_003|-6.56|1|13.815|0.9|2|0.05|0|8b5a2b|1
B|3F|DoorLeaf|3F_DoorLeaf_004|-6.56|1|20.64|0.9|2|0.05|0|8b5a2b|1
B|3F|DoorLeaf|3F_DoorLeaf_005|4.87|1|0.685|0.9|2|0.05|0|8b5a2b|1
B|3F|DoorLeaf|3F_DoorLeaf_006|4.87|1|5.365|0.9|2|0.05|0|8b5a2b|1
B|3F|DoorLeaf|3F_DoorLeaf_007|4.87|1|11.085|0.9|2|0.05|0|8b5a2b|1
B|3F|DoorLeaf|3F_DoorLeaf_008|4.87|1|18.235|0.9|2|0.05|0|8b5a2b|1
B|3F|DoorLeaf|3F_DoorLeaf_009|-3.345|1|24.5|0.05|2|0.9|0|8b5a2b|1
B|3F|EVShaft|3F_EVShaft_001|0|1.7|0|2.9|3.4|2.9|0|8a949e|1
B|3F|EVDoor|3F_EVDoor_001|0|1.05|1.5|1.5|2.1|0.12|0|4a5058|1
";
}
#endif
