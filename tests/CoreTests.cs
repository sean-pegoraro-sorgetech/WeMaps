using System;
using System.IO;
using System.Linq;
using System.Text;
using WeSuite;
using WeMaps;
class CoreTests {
 static int count;
 static void Check(bool value,string label){if(!value)throw new Exception(label);Console.WriteLine("PASS "+label);count++;}
 static void Throws(Action action,string label){bool thrown=false;try{action();}catch(InvalidOperationException){thrown=true;}Check(thrown,label);}
 static void Main(string[] args){if(args.Length==3){var child=new Workspace(args[0]);try{child.Write("notes",args[1],new SharedNote{Id=args[1],Text=args[2]},0);Environment.Exit(0);}catch(ConflictException){Environment.Exit(2);}return;}string root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"WeSuite-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
  try{
   var a=new Workspace(root);var b=new Workspace(root);
   var p=a.GetProfile();Check(b.GetProfile().Id==p.Id,"one identity when either app starts first");
   p.Name="Changed in WeMaps";a.SaveProfile(p);Check(b.GetProfile().Name==p.Name,"profile changes cross client instances");
   var note=new SharedNote{Text="private linked text"};var v=a.Write("notes",note.Id,note,0);
   Check(b.Read<SharedNote>("notes",note.Id).Value.Text==note.Text,"notes usable with source app closed");
   var old=b.Read<SharedNote>("notes",note.Id);note.Text="changed";a.Write("notes",note.Id,note,v.Revision);
   Throws(()=>b.Write("notes",note.Id,old.Value,old.Revision),"stale writes rejected");
   Check(b.Read<SharedNote>("notes",note.Id).Value.Text=="changed","conflict does not overwrite content");
   var bytes=File.ReadAllBytes(Path.Combine(root,"notes",note.Id+".wedata"));Check(!Encoding.UTF8.GetString(bytes).Contains("changed"),"record body encrypted at rest");
   Throws(()=>a.Read<SharedNote>("notes","../escape"),"invalid IDs rejected");
   var map=MapDocument.Create("My map");var child=map.Add(map.RootId,"child");var grand=map.Add(child.Id,"grandchild");
   Throws(()=>map.Reparent(child.Id,grand.Id),"cycles rejected");
   map.Nodes.First(n=>n.Id==child.Id).Collapsed=true;Check(map.Visible().Count()==2,"collapsed descendants hidden");
   map.Remove(child.Id);Check(map.Nodes.Count==1,"subtree removed without dangling parents");
   Throws(()=>map.Remove(map.RootId),"root cannot be deleted");
   var tree=MapDocument.Create("Layout");var branch=tree.Insert(tree.RootId,false,"First");var next=tree.Insert(branch.Id,true,"Next");var leaf=tree.Insert(branch.Id,false,"Leaf");
   Check(next.ParentId==tree.RootId&&leaf.ParentId==branch.Id,"keyboard insertion distinguishes siblings and children");
   Check(tree.BranchSide(next)==tree.BranchSide(branch),"sibling keeps the same side of the central topic");
   for(int i=0;i<12;i++)tree.Insert(i%2==0?branch.Id:next.Id,false,"Idea "+i);
   tree.Arrange(n=>180,n=>54);
   Check(!tree.Nodes.Any(aNode=>tree.Nodes.Any(bNode=>aNode.Id!=bNode.Id&&aNode.X<bNode.X+180&&aNode.X+180>bNode.X&&aNode.Y<bNode.Y+54&&aNode.Y+54>bNode.Y)),"subtree layout stays collision-free with growing branches");
   var position=tree.Nodes.Select(n=>n.X+":"+n.Y).ToArray();tree.Arrange(n=>180,n=>54);Check(position.SequenceEqual(tree.Nodes.Select(n=>n.X+":"+n.Y)),"layout is stable when content has not changed");
   var m=a.Write("maps",map.Id,map,0);Check(b.Read<MapDocument>("maps",map.Id).Value.Title=="My map","map persisted independently");
   var backupPath=Path.Combine(root,"maps",map.Id+".wedata");map.Title="Next";a.Write("maps",map.Id,map,m.Revision);File.WriteAllText(backupPath,"interrupted file");
   Check(b.Read<MapDocument>("maps",map.Id).Value.Title=="My map","corrupt current record recovers committed backup");
   var shared=b.Read<SharedNote>("notes",note.Id);shared.Value.KeepReferences.Add(map.Id);b.Write("notes",note.Id,shared.Value,shared.Revision);Check(a.Read<SharedNote>("notes",note.Id).Value.IsProtected,"map link protects retained note");
   Check(a.List<SharedNote>("notes").Count()==1,"enumeration excludes backup files");
   var future=File.ReadAllBytes(backupPath);future[4]=2;File.WriteAllBytes(backupPath,future);bool unsupported=false;try{b.Read<MapDocument>("maps",map.Id);}catch(NotSupportedException){unsupported=true;}Check(unsupported,"future schema rejected without fallback overwrite");
   string concurrent=Guid.NewGuid().ToString("N");string exe=System.Reflection.Assembly.GetExecutingAssembly().Location;var start=new System.Diagnostics.ProcessStartInfo(exe,"\""+root+"\" "+concurrent+" first"){UseShellExecute=false,CreateNoWindow=true};using(var one=System.Diagnostics.Process.Start(start)){start.Arguments="\""+root+"\" "+concurrent+" second";using(var two=System.Diagnostics.Process.Start(start)){one.WaitForExit();two.WaitForExit();Check(new[]{one.ExitCode,two.ExitCode}.OrderBy(x=>x).SequenceEqual(new[]{0,2}),"cross-process writers serialize without lost updates");}}
   var image=a.AddImage(new byte[]{1,2,3,4},"image.png");var duplicate=b.AddImage(new byte[]{1,2,3,4},"other.png");Check(image.Id==duplicate.Id&&Directory.GetFiles(Path.Combine(root,"shared"),"*.webin").Length==1,"shared attachments deduplicated");Check(b.ReadImage(image).SequenceEqual(new byte[]{1,2,3,4}),"encrypted attachment round trip");
   Console.WriteLine("ALL "+count+" CORE CHECKS PASSED");
  }finally{Directory.Delete(root,true);}
 }
}
