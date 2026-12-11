using System;using System.Linq;using System.Threading.Tasks;using System.Windows;using System.Windows.Controls;using System.Windows.Input;using System.Windows.Media;using System.Windows.Threading;using WeSuite;
namespace WeMaps {
 public partial class MapWindow {
  Task<bool> committing;
  string newNodeId;
  bool continuing;
  TextBlock editorPlaceholder;
  async void AddNode(bool sibling){await CreateBranch(sibling);}
  async Task CreateBranch(bool sibling){
   if(!await CommitEditor()||Canvas.Document==null)return;
   var anchor=Selected??Canvas.Document.Find(Canvas.Document.RootId);
   Snapshot();Canvas.CaptureLayout();var node=Canvas.Document.Insert(anchor.Id,sibling,"");newNodeId=node.Id;
   Canvas.PlaceBranch(node);Canvas.ArrangeBranches();Canvas.SelectedId=node.Id;Canvas.EnsureVisible(node);Canvas.AnimateLayout();StartEdit();await Persist();UpdateHistory();
  }
  void StartEdit(){
   if(editor!=null||Selected==null)return;var node=Selected;
   Canvas.CaptureLayout();if(Canvas.Document.Zoom<.8){var r=Canvas.Bounds(node);Canvas.Document.Zoom=1;Canvas.Document.PanX=Canvas.ActualWidth/2-r.X-r.Width/2;Canvas.Document.PanY=Canvas.ActualHeight/2-r.Y-r.Height/2;}
   Canvas.EnsureVisible(node);Canvas.AnimateLayout();editNodeId=node.Id;editOriginalText=node.Text;
   editor=new TextBox{Text=node.Text==L.T("Untitled map")?"":node.Text,AcceptsReturn=true,AcceptsTab=false,TextWrapping=TextWrapping.Wrap,BorderThickness=new Thickness(0),Background=Brushes.Transparent,VerticalContentAlignment=VerticalAlignment.Center,MaxHeight=180,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
   System.Windows.Automation.AutomationProperties.SetName(editor,L.T("Idea text"));
   editBox=new Border{CornerRadius=new CornerRadius(node.Id==Canvas.Document.RootId?15:13),HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,BorderThickness=new Thickness(1.4),Background=UiTheme.Brush(node.Id==Canvas.Document.RootId?UiTheme.Root:UiTheme.Node)};
   var field=new Grid();field.Children.Add(editor);editorPlaceholder=new TextBlock{Text=L.T(node.Id==Canvas.Document.RootId?"Central topic":"Write an idea…"),FontSize=node.Id==Canvas.Document.RootId?16:14,IsHitTestVisible=false,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(14,10,14,10)};editorPlaceholder.SetResourceReference(TextBlock.ForegroundProperty,"Muted");field.Children.Add(editorPlaceholder);editBox.Child=field;editBox.SetResourceReference(Border.BorderBrushProperty,"Accent");overlay.Children.Add(editBox);Canvas.Editing=true;Canvas.EditingId=node.Id;Canvas.InvalidateVisual();UpdateNodeTools();PositionEditor();
   editor.TextChanged+=delegate{PositionEditor();};
   editor.PreviewKeyDown+=async delegate(object sender,KeyEventArgs e){
    if(e.Key==System.Windows.Input.Key.Escape){e.Handled=true;await CancelEditor();}
    else if(e.Key==System.Windows.Input.Key.Tab||(e.Key==System.Windows.Input.Key.Enter&&(Keyboard.Modifiers&ModifierKeys.Shift)==0)){
     e.Handled=true;if(continuing)return;if(string.IsNullOrWhiteSpace(editor.Text)){await CancelEditor();return;}continuing=true;
     try{bool child=e.Key==System.Windows.Input.Key.Tab;bool finish=(Keyboard.Modifiers&ModifierKeys.Control)!=0;if(await CommitEditor()&&!finish)await CreateBranch(!child);}finally{continuing=false;}
    }
   };
   if(help!=null)help.Text=L.T("Tab: branch · Enter: next idea · Esc: cancel");
   editor.Focus();editor.SelectAll();var input=editor;Dispatcher.BeginInvoke(new Action(()=>{if(editor==input){input.Focus();Keyboard.Focus(input);}}),DispatcherPriority.Input);
  }
  void PositionEditor(){if(editor==null||Canvas.Document==null)return;var node=Canvas.Document.Find(editNodeId);if(node==null)return;var screen=Canvas.ScreenBounds(node);var bounds=Canvas.Bounds(node);double scale=screen.Width/bounds.Width;var measure=WeSuite.Workspace.Clone(node);measure.Text=editor.Text.Length==0?L.T(node.Id==Canvas.Document.RootId?"Central topic":"Write an idea…"):editor.Text;var size=Canvas.Bounds(measure);double width=Math.Max(124,Math.Min(360,(size.Width+10)*scale));double imageOffset=node.Images.Count>0?116*scale:0;
   editorPlaceholder.Visibility=editor.Text.Length==0?Visibility.Visible:Visibility.Collapsed;editorPlaceholder.FontSize=(node.Id==Canvas.Document.RootId?16:14)*Math.Max(.8,scale);editor.FontSize=(node.Id==Canvas.Document.RootId?16:14)*Math.Max(.8,scale);editor.FontWeight=node.Id==Canvas.Document.RootId?FontWeights.SemiBold:FontWeights.Normal;editor.Padding=new Thickness(14*Math.Max(.8,scale),10*Math.Max(.8,scale),14*Math.Max(.8,scale),10*Math.Max(.8,scale));
   editBox.Width=width;editBox.MinHeight=Math.Max(44,(size.Height-(node.Images.Count>0?116:0))*scale);editBox.MaxHeight=200;editBox.Margin=new Thickness(Math.Max(8,Math.Min(overlay.ActualWidth-width-8,screen.X)),Math.Max(8,Math.Min(overlay.ActualHeight-220,screen.Y+imageOffset)),0,0);
  }
  Task<bool> CommitEditor(){if(committing!=null&&!committing.IsCompleted)return committing;committing=CommitEditorCore();return committing;}
  async Task<bool> CommitEditorCore(){
   if(editor==null)return true;var input=editor;var document=Canvas.Document;var node=document.Find(editNodeId);if(node==null){StopEditor();return true;}string text=input.Text.Trim();
   if(string.IsNullOrWhiteSpace(text)&&node.Images.Count==0){if(newNodeId==node.Id){await CancelEditor();return true;}if(string.IsNullOrWhiteSpace(editOriginalText)){SetStatus("Write an idea to continue");return false;}StopEditor();return true;}
   if(text==editOriginalText){StopEditor();return true;}
   bool fresh=newNodeId==node.Id;if(!fresh&&node.NoteId==null)Snapshot();
   try{
    if(node.NoteId!=null){var latest=await Task.Run(()=>Workspace.Read<SharedNote>("notes",node.NoteId));if(latest==null)throw new System.IO.IOException(L.T("Linked note is missing."));if(latest.Value.Text!=editOriginalText&&latest.Value.Text!=text)throw new ConflictException();var changed=WeSuite.Workspace.Clone(latest.Value);changed.Text=text;notes[changed.Id]=await Task.Run(()=>Workspace.Write("notes",changed.Id,changed,latest.Revision));}
    Canvas.CaptureLayout();node.Text=text;if(node.Id==document.RootId){document.Title=text.Replace("\n"," ");title.Text=document.Title;}newNodeId=null;StopEditor();Canvas.ArrangeBranches();Canvas.EnsureVisible(node);Canvas.AnimateLayout();if(!await Persist())return false;await ReloadMaps();UpdateHistory();return true;
   }catch(Exception error){Canvas.SelectedId=node.Id;SetStatus(error is ConflictException?"This note changed in Nota. Your draft is still here; copy it before reloading.":error.Message);return false;}
  }
  async Task CancelEditor(){var id=editNodeId;bool fresh=newNodeId==id;StopEditor();if(!fresh||Canvas.Document==null)return;var node=Canvas.Document.Find(id);if(node==null||node.Id==Canvas.Document.RootId)return;Canvas.CaptureLayout();string parent=node.ParentId;Canvas.Document.Remove(id);if(undo.Count>0&&undo.Peek().Find(id)==null)undo.Pop();UpdateHistory();newNodeId=null;Canvas.ArrangeBranches();Canvas.Select(Canvas.Document.Find(parent));Canvas.AnimateLayout();await Persist();await ReloadMaps();}
  void StopEditor(){if(editBox!=null)overlay.Children.Remove(editBox);editor=null;editBox=null;editNodeId=null;Canvas.Editing=false;Canvas.EditingId=null;Canvas.InvalidateVisual();Canvas.Focus();UpdateNodeTools();if(help!=null)help.Text=L.T("Tab: branch · Enter: next idea");}
  void TypeToEdit(object sender,TextCompositionEventArgs e){if(editor!=null||Keyboard.FocusedElement is TextBox||Selected==null||(Keyboard.Modifiers&(ModifierKeys.Control|ModifierKeys.Alt))!=0||string.IsNullOrWhiteSpace(e.Text))return;StartEdit();if(editor!=null){editor.Text=e.Text;editor.CaretIndex=editor.Text.Length;e.Handled=true;}}
  async void Key(object sender,KeyEventArgs e){
   if(editor!=null||Keyboard.FocusedElement is TextBox)return;bool ctrl=(Keyboard.Modifiers&ModifierKeys.Control)!=0;
   if(ctrl&&e.Key==System.Windows.Input.Key.N){e.Handled=true;await NewMap();}
   else if(ctrl&&e.Key==System.Windows.Input.Key.B){ToggleSidebar();e.Handled=true;}
   else if(ctrl&&e.Key==System.Windows.Input.Key.F){if(searchBox.Visibility!=Visibility.Visible)ToggleSearch();else search.Focus();e.Handled=true;}
   else if(ctrl&&e.Key==System.Windows.Input.Key.Z){Undo(false);e.Handled=true;}
   else if(ctrl&&e.Key==System.Windows.Input.Key.Y){Undo(true);e.Handled=true;}
   else if(ctrl&&e.Key==System.Windows.Input.Key.V){PasteImage();e.Handled=true;}
   else if(ctrl&&e.Key==System.Windows.Input.Key.D0){Canvas.Fit();SaveView();e.Handled=true;}
   else if(ctrl&&e.Key==System.Windows.Input.Key.D1){Zoom(1/Canvas.Document.Zoom);e.Handled=true;}
   else if(e.Key==System.Windows.Input.Key.Tab){e.Handled=true;await CreateBranch(false);}
   else if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;await CreateBranch(true);}
   else if(e.Key==System.Windows.Input.Key.F2){StartEdit();e.Handled=true;}
   else if(e.Key==System.Windows.Input.Key.Delete||e.Key==System.Windows.Input.Key.Back){DeleteNode();e.Handled=true;}
   else if(e.Key==System.Windows.Input.Key.Escape){Canvas.Select(null);e.Handled=true;}
   else if(e.Key==System.Windows.Input.Key.Left||e.Key==System.Windows.Input.Key.Right||e.Key==System.Windows.Input.Key.Up||e.Key==System.Windows.Input.Key.Down){Navigate(e.Key);e.Handled=true;}
  }
  void Navigate(System.Windows.Input.Key key){if(Canvas.Document==null)return;var currentNode=Selected??Canvas.Document.Find(Canvas.Document.RootId);var r=Canvas.Bounds(currentNode);var origin=new Point(r.X+r.Width/2,r.Y+r.Height/2);bool horizontal=key==System.Windows.Input.Key.Left||key==System.Windows.Input.Key.Right;int sign=key==System.Windows.Input.Key.Left||key==System.Windows.Input.Key.Up?-1:1;var target=Canvas.Document.Visible().Where(n=>n.Id!=currentNode.Id).Select(n=>new{Node=n,Rect=Canvas.Bounds(n)}).Select(x=>new{Node=x.Node,Along=(horizontal?x.Rect.X+x.Rect.Width/2-origin.X:x.Rect.Y+x.Rect.Height/2-origin.Y)*sign,Across=horizontal?Math.Abs(x.Rect.Y+x.Rect.Height/2-origin.Y):Math.Abs(x.Rect.X+x.Rect.Width/2-origin.X)}).Where(x=>x.Along>1).OrderBy(x=>x.Along+x.Across*2).FirstOrDefault();if(target!=null)Canvas.Reveal(target.Node);else Canvas.Select(currentNode);}
 }
}
