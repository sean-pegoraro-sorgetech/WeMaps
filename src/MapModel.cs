using System;
using System.Collections.Generic;
using System.Linq;
using WeSuite;
namespace WeMaps {
 public sealed class MapNode {
  public string Id{get;set;}public string ParentId{get;set;}public string Text{get;set;}public string Color{get;set;}
  public double X{get;set;}public double Y{get;set;}public bool Collapsed{get;set;}public bool Done{get;set;}
  public int Side{get;set;}
  public DateTime? CompletedAt{get;set;}public string NoteId{get;set;}public List<Attachment> Images{get;set;}
  public MapNode(){Id=Guid.NewGuid().ToString("N");Text="";Images=new List<Attachment>();}
 }
 public sealed class MapDocument {
  public string Id{get;set;}public string Title{get;set;}public string RootId{get;set;}public List<MapNode> Nodes{get;set;}
  public bool Pinned{get;set;}public bool Deleted{get;set;}public double Zoom{get;set;}public double PanX{get;set;}public double PanY{get;set;}public int Order{get;set;}public DateTime Updated{get;set;}
  public bool FreeLayout{get;set;}
  public MapDocument(){Id=Guid.NewGuid().ToString("N");Nodes=new List<MapNode>();Zoom=1;PanX=320;PanY=300;Updated=DateTime.UtcNow;}
  public static MapDocument Create(string title){var m=new MapDocument{Title=title};var n=new MapNode{Text=title};m.RootId=n.Id;m.Nodes.Add(n);return m;}
  public MapNode Find(string id){return Nodes.FirstOrDefault(n=>n.Id==id);}
  public int BranchSide(MapNode node){while(node.ParentId!=null&&node.ParentId!=RootId)node=Find(node.ParentId);return node.Side!=0?node.Side:(node.X<Find(RootId).X?-1:1);}
  public MapNode Insert(string selected,bool sibling,string text){var anchor=Find(selected)??Find(RootId);var parent=sibling&&anchor.ParentId!=null?Find(anchor.ParentId):anchor;int side=parent.Id==RootId?(sibling&&anchor.Id!=RootId?BranchSide(anchor):(Nodes.Count(n=>n.ParentId==RootId&&BranchSide(n)>0)<=Nodes.Count(n=>n.ParentId==RootId&&BranchSide(n)<0)?1:-1)):BranchSide(parent);var result=Add(parent.Id,text);result.Side=side;if(sibling&&anchor.ParentId!=null){Nodes.Remove(result);Nodes.Insert(Nodes.IndexOf(anchor)+1,result);}return result;}
  // Measure whole subtrees before positioning them: new branches never pile up.
  public void Arrange(Func<MapNode,double> width,Func<MapNode,double> height){
   var root=Find(RootId);var spans=new Dictionary<string,double>();
   Func<MapNode,double> measure=null;measure=node=>{var children=Nodes.Where(n=>n.ParentId==node.Id).ToList();double span=height(node);if(!node.Collapsed&&children.Count>0)span=Math.Max(span,children.Sum(n=>measure(n))+(children.Count-1)*24);spans[node.Id]=span;return span;};
   Action<MapNode,double,int> place=null;place=(node,center,side)=>{node.Y=center-height(node)/2;node.Side=side;if(node.Collapsed)return;var children=Nodes.Where(n=>n.ParentId==node.Id).ToList();double y=center-(children.Sum(n=>spans[n.Id])+Math.Max(0,children.Count-1)*24)/2;foreach(var child in children){child.X=side>0?node.X+width(node)+64:node.X-width(child)-64;place(child,y+spans[child.Id]/2,side);y+=spans[child.Id]+24;}};
   foreach(int side in new[]{-1,1}){var children=Nodes.Where(n=>n.ParentId==RootId&&BranchSide(n)==side).ToList();foreach(var child in children)measure(child);double y=root.Y+height(root)/2-(children.Sum(n=>spans[n.Id])+Math.Max(0,children.Count-1)*32)/2;foreach(var child in children){child.X=side>0?root.X+width(root)+72:root.X-width(child)-72;place(child,y+spans[child.Id]/2,side);y+=spans[child.Id]+32;}}
  }
  public MapNode Add(string parent,string text){var p=Find(parent);if(p==null)throw new InvalidOperationException("Parent does not exist.");int siblings=Nodes.Count(item=>item.ParentId==parent);var n=new MapNode{ParentId=parent,Text=text,X=p.X+280*(parent==RootId?(siblings%2==0?1:-1):(p.X<0?-1:1)),Y=p.Y+(parent==RootId?siblings/2:siblings)*110,Color=parent==RootId?new[]{"#87B79C","#8F9AFF","#E5B94C","#CB8B7B"}[siblings%4]:p.Color};Nodes.Add(n);p.Collapsed=false;return n;}
  public HashSet<string> Descendants(string id){var result=new HashSet<string>();var queue=new Queue<string>();queue.Enqueue(id);while(queue.Count>0){string p=queue.Dequeue();foreach(var n in Nodes.Where(n=>n.ParentId==p))if(result.Add(n.Id))queue.Enqueue(n.Id);}return result;}
  public void Reparent(string id,string parent){if(id==RootId||Find(id)==null||Find(parent)==null||id==parent||Descendants(id).Contains(parent))throw new InvalidOperationException("A branch cannot contain its own parent.");Find(id).ParentId=parent;Find(parent).Collapsed=false;}
  public void Remove(string id){if(id==RootId)throw new InvalidOperationException("The central topic cannot be removed.");var ids=Descendants(id);ids.Add(id);Nodes.RemoveAll(n=>ids.Contains(n.Id));}
  public IEnumerable<MapNode> Visible(){var hidden=new HashSet<string>();foreach(var n in Nodes.Where(n=>n.Collapsed))hidden.UnionWith(Descendants(n.Id));return Nodes.Where(n=>!hidden.Contains(n.Id));}
  public void Validate(){if(Nodes==null||Nodes.Count==0||Nodes.Count>10000||Nodes.Any(n=>n==null)||Nodes.Select(n=>n.Id).Distinct().Count()!=Nodes.Count||Find(RootId)==null)throw new InvalidOperationException("Invalid map.");foreach(var n in Nodes){Guid id;if(!Guid.TryParseExact(n.Id,"N",out id)||double.IsNaN(n.X)||double.IsInfinity(n.X)||double.IsNaN(n.Y)||double.IsInfinity(n.Y)||Math.Abs(n.X)>1000000||Math.Abs(n.Y)>1000000)throw new InvalidOperationException("Invalid node.");if(n.Id!=RootId&&(Find(n.ParentId)==null||Descendants(n.Id).Contains(n.Id)))throw new InvalidOperationException("Invalid map branches.");n.Images=n.Images??new List<Attachment>();n.Text=n.Text??"";}if(Find(RootId).ParentId!=null)throw new InvalidOperationException("Invalid root.");Zoom=Math.Max(.15,Math.Min(3,double.IsNaN(Zoom)?1:Zoom));}
 }
 public sealed class Preferences {
  public string Language{get;set;}public string Theme{get;set;}public bool ReducedMotion{get;set;}public bool Sidebar{get;set;}public double SidebarWidth{get;set;}public string SelectedMap{get;set;}
  public string Background{get;set;}public string Foreground{get;set;}public string Accent{get;set;}public string NodeColor{get;set;}public string Connector{get;set;}
  public Preferences(){Language="it";Theme="Dark";Sidebar=true;SidebarWidth=224;}
 }
}
