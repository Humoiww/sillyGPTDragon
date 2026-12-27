using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
partial class Dragon {
 // Orthographic passes share a camera. Cache the two stationary meshes at
 // high resolution; only the brooch needs to be projected again in motion.
 sealed class DenArt21:Grid {
  public DenState21 State;
  readonly Image rear=new Image(),rim=new Image();
  public readonly Image Behind=new Image{IsHitTestVisible=false};
  readonly Viewport3D gem=new Viewport3D{IsHitTestVisible=false};
  readonly AxisAngleRotation3D spin=new AxisAngleRotation3D(new Vector3D(0,0,1),0);
  readonly TranslateTransform3D rise=new TranslateTransform3D();
  readonly ScaleTransform3D grow=new ScaleTransform3D(1,1,1,0,-.91,.36);
  readonly SolidColorBrush stone=new SolidColorBrush();
  static readonly string[] colors={"#58427D","#A079CE","#E0C5FC","#FFF1E0","#FFBC65","#FC8CA6","#674B95","#8DD8E7"};
  static void Lights(Viewport3D v,Model3DGroup g){
   v.Camera=new OrthographicCamera(new Point3D(0,-4.7,2.28),new Vector3D(0,4.7,-1.72),new Vector3D(0,0,1),2.32);
   g.Children.Add(new AmbientLight(Color.FromRgb(101,94,118)));
   g.Children.Add(new DirectionalLight(Color.FromRgb(172,157,155),new Vector3D(.55,.6,-1)));
   g.Children.Add(new DirectionalLight(Color.FromRgb(84,93,133),new Vector3D(-1,.4,-.25)));
   g.Children.Add(new DirectionalLight(Color.FromRgb(140,120,128),new Vector3D(-.2,-.8,-.6)));
   v.Children.Add(new ModelVisual3D{Content=g});
  }
  static BitmapSource Bake(Model3DGroup g){
   var v=new Viewport3D();Lights(v,g);g.Freeze();
   v.Measure(new Size(696,564));v.Arrange(new Rect(0,0,696,564));v.UpdateLayout();
   var b=new RenderTargetBitmap(696,564,96,96,PixelFormats.Pbgra32);b.Render(v);b.Freeze();return b;
  }
  public readonly Int32Rect Ink;
  static Int32Rect InkBounds(BitmapSource a,BitmapSource b){
   int w=a.PixelWidth,h=a.PixelHeight,l=w,r=-1,t=h,d=-1;
   var bytes=new byte[w*h*4];
   foreach(var pass in new[]{a,b}){
    pass.CopyPixels(bytes,w*4,0);
    for(int y=0;y<h;y++)for(int x=0;x<w;x++){
     if(bytes[(y*w+x)*4+3]==0)continue;
     l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);d=Math.Max(d,y);
    }
   }
   return r<l?new Int32Rect(0,0,w,h):new Int32Rect(l,t,r-l+1,d-t+1);
  }
  public DenArt21(){
   var groups=new[]{new Model3DGroup(),new Model3DGroup(),new Model3DGroup()};
   using(var r=new BinaryReader(File.OpenRead(System.IO.Path.Combine(home,"Den23","shell.bin")))){
    while(r.BaseStream.Position<r.BaseStream.Length){
     int layer=r.ReadByte(),c=r.ReadByte(),n=r.ReadInt32(),t=r.ReadInt32();
     var mesh=new MeshGeometry3D();
     for(int i=0;i<n;i++){
      mesh.Positions.Add(new Point3D(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()));
      mesh.Normals.Add(new Vector3D(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()));
     }
     for(int i=0;i<t*3;i++)mesh.TriangleIndices.Add(r.ReadUInt16());
     mesh.Freeze();
     var material=new MaterialGroup();
     material.Children.Add(new DiffuseMaterial(c==8?stone:new SolidColorBrush((Color)ColorConverter.ConvertFromString(colors[c]))));
     material.Children.Add(new SpecularMaterial(new SolidColorBrush(c==8||c==4?Colors.White:Color.FromRgb(68,59,75)),c==8?13:28));
     groups[layer].Children.Add(new GeometryModel3D(mesh,material));
    }
   }
   var back=Bake(groups[0]);var front=Bake(groups[1]);Ink=InkBounds(back,front);
   rear.Source=Behind.Source=new CroppedBitmap(back,Ink);rim.Source=new CroppedBitmap(front,Ink);
   foreach(var i in new[]{rear,rim,Behind}){i.Stretch=Stretch.Fill;RenderOptions.SetBitmapScalingMode(i,BitmapScalingMode.HighQuality);}
   var tr=new Transform3DGroup();tr.Children.Add(grow);tr.Children.Add(new RotateTransform3D(spin,0,-.91,.36));tr.Children.Add(rise);
   groups[2].Transform=tr;Lights(gem,groups[2]);
   // Project the jewel in its original camera coordinates inside the trimmed surface.
   var overlay=new Canvas{IsHitTestVisible=false,ClipToBounds=true};
   overlay.Children.Add(gem);
   overlay.SizeChanged+=delegate{
    double sx=overlay.ActualWidth/Ink.Width,sy=overlay.ActualHeight/Ink.Height;
    gem.Width=696*sx;gem.Height=564*sy;
    Canvas.SetLeft(gem,-Ink.X*sx);Canvas.SetTop(gem,-Ink.Y*sy);
   };
   Children.Add(rear);Children.Add(rim);Children.Add(overlay);
  }
  public void Seat(bool b){rear.Visibility=b?Visibility.Hidden:Visibility.Visible;Behind.Visibility=b?Visibility.Visible:Visibility.Hidden;}
  public void Pose(double lift,double turn){
   stone.Color=(Color)ColorConverter.ConvertFromString(jewel21[State.Selected]);
   rise.OffsetX=(State.Right?-1:1)*.69*lift;rise.OffsetZ=.83*lift;spin.Angle=turn*180;
   grow.ScaleX=grow.ScaleY=grow.ScaleZ=1+.93*lift;
  }
 }
 bool seated23;
 void Seat23(bool b){
  if(denArt21==null||b==seated23)return;
  seated23=b;denArt21.Seat(b);Sync23();
 }
 void Sync23(){
  if(!seated23||denWindow21==null)return;
  var image=denArt21.Behind;
  image.Width=denWindow21.Width;image.Height=denWindow21.Height;
  Canvas.SetLeft(image,denWindow21.Left-Left);Canvas.SetTop(image,denWindow21.Top-Top-headroom17);
  if(rim31!=null){
   rim31.Width=image.Width;rim31.Height=image.Height;
   Canvas.SetLeft(rim31,Canvas.GetLeft(image));Canvas.SetTop(rim31,Canvas.GetTop(image));
  }
 }
}
