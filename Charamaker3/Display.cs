using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Vortice.Direct2D1;
using Vortice.Mathematics;
using System.Drawing;
using System.Numerics;
using Vortice;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.IO.Compression;
using Vortice.DirectWrite;
using Charamaker3.Shapes;
using Rectangle = Charamaker3.Shapes.Rectangle;
using System.Threading;
using Vortice.Dxc;
using Vortice.Direct3D12;
using Vortice.DCommon;
using Vortice.Direct2D1;
using Vortice.Mathematics;
using Color = System.Drawing.Color;

namespace Charamaker3
{
    /// <summary>
    /// レンダーのセット！
    /// </summary>
    public class C3RenderSet
    {
        public ID2D1RenderTarget Render;

        public ID2D1DeviceContext DeviceContext;

        /// <summary>
        /// ファクトリー
        /// </summary>
        public IDWriteFactory WriteFactory;
        /// <summary>
        /// テクスチャ描画に使うエフェクトたち
        /// </summary>
        public Vortice.Direct2D1.Effects.AffineTransform2D ECrop0=null;
        public Vortice.Direct2D1.Effects.Crop ECrop1 = null;
        public Vortice.Direct2D1.Effects.AffineTransform2D ECrop2 = null;
        public Vortice.Direct2D1.Effects.ColorMatrix EBlend = null;
        public Vortice.Direct2D1.Effects.GaussianBlur EBlur = null;
        public Vortice.Direct2D1.Effects.TableTransfer EBlurOpacity = null;
        public Vortice.Direct2D1.Effects.AffineTransform2D ETrans = null;
        /// <summary>
        /// エフェクトとかも確保してくれる
        /// </summary>
        /// <param name="render"></param>
        public C3RenderSet(ID2D1RenderTarget render) 
        {
            this.Render = render;
            this.DeviceContext=this.Render.QueryInterface<ID2D1DeviceContext>();

            this.ECrop0 = new Vortice.Direct2D1.Effects.AffineTransform2D(DeviceContext);
            this.ECrop1 = new Vortice.Direct2D1.Effects.Crop(DeviceContext);
            this.ECrop2 = new Vortice.Direct2D1.Effects.AffineTransform2D(DeviceContext);
            this.EBlend = new Vortice.Direct2D1.Effects.ColorMatrix(DeviceContext);
            this.EBlur = new Vortice.Direct2D1.Effects.GaussianBlur(DeviceContext);
            this.EBlurOpacity = new Vortice.Direct2D1.Effects.TableTransfer(DeviceContext);
        
            this.ETrans = new Vortice.Direct2D1.Effects.AffineTransform2D(DeviceContext);
            
            DWrite.DWriteCreateFactory<IDWriteFactory>(Vortice.DirectWrite.FactoryType.Shared,out this.WriteFactory);
        }
        /// <summary>
        /// レンダーまでは開放しない
        /// </summary>
         ~C3RenderSet()
        {
            ECrop0?.Release();
            ECrop1?.Release();
            ECrop2?.Release();
            EBlend?.Release();
            EBlur?.Release();
            EBlurOpacity?.Release();
            ETrans?.Release();
            DeviceContext?.Release();

        }
        public static bool operator ==(C3RenderSet a, C3RenderSet b)
        {
            return a.Render == b.Render;
        }
        public static bool operator !=(C3RenderSet a, C3RenderSet b)
        {
            return a.Render != b.Render;
        }
    }

    /// <summary>
    /// レンダーのセット！
    /// </summary>
    public class C3BitmapRenderSet: C3RenderSet
    {

        /// <summary>
        /// エフェクトとかも確保してくれる
        /// </summary>
        /// <param name="render"></param>
        public C3BitmapRenderSet(ID2D1BitmapRenderTarget render) : base(render)
        {
            var bitmapProperties = new BitmapProperties1();
            bitmapProperties.BitmapOptions = BitmapOptions.CannotDraw | BitmapOptions.CpuRead;
            bitmapProperties.PixelFormat = render.PixelFormat;
            

            //DeviceContext.Fac
            Bitmap1 = this.DeviceContext.CreateBitmap(DeviceContext.PixelSize, IntPtr.Zero
                    , 0, bitmapProperties);

           
        }
        /// <summary>
        /// 事前に用意しておく
        /// </summary>
        public ID2D1Bitmap1 Bitmap1;
        //BitmapProperties1 _bitmapProperties;
        public ID2D1BitmapRenderTarget BitmapRender { get { return (ID2D1BitmapRenderTarget)Render; } }

        /// <summary>
        /// レンダーまでは開放しない
        /// </summary>
        ~C3BitmapRenderSet()
        {
            Bitmap1?.Release();

        }
    }
    /// <summary>
    /// カメラは現在、SAVE不可
    /// </summary>
    public class Camera : Drawable
    {
        public Entity watchRect;
        /// <summary>
        /// レンダー
        /// </summary>
        public C3RenderSet render;

        public ID2D1BitmapRenderTarget Brender
        {
            get
            {
                if (!_isBitmap) return null;
                return (ID2D1BitmapRenderTarget)render.Render;
            }
        }
        public bool IsBitmap { get { return _isBitmap; } }
        /// <summary>
        /// このカメラがビットマップか。
        /// </summary>
        protected bool _isBitmap;
        /// <summary>
        /// ディスプレイ
        /// </summary>
        public Display d;

        /// <summary>
        /// 描画を停止する。
        /// </summary>
        public bool stopDraw = false;


        /// <summary>
        /// ヒットボックスの表示フラグ
        /// </summary>
        public bool HitboxVisible = false;

        public override void copy(Component c)
        {
            var cc = (Camera)c;
            cc.watchRect = this.watchRect!=null? this.watchRect.clone():null;
            cc.render = this.render;

            cc._isBitmap = this._isBitmap;
            cc.d = this.d;
            cc.stopDraw = this.stopDraw;
            cc.HitboxVisible = this.HitboxVisible;

            base.copy(c);
        }

        /// <summary>
        /// カメラのx解像度。draw関数の中だとこっち
        /// </summary>
        public float resolx
        {
            get
            {
                return render.Render.Size.Width / Mathf.abs(watchRect.w);
            }
        }
        /// <summary>
        /// カメラのx解像度。draw関数の中だとこっち
        /// </summary>
        public float resoly
        {
            get { return render.Render.Size.Height / Mathf.abs(watchRect.h); }
        }
        /// <summary>
        /// 注意！いろいろnull!
        /// </summary>
        public Camera() 
        {
        
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="WatchRect">この人は別途worldに追加した方がいい</param>
        /// <param name="z"></param>
        /// <param name="col"></param>
        /// <param name="render"></param>
        /// <param name="d"></param>
        public Camera(Entity WatchRect, float z, ColorC col,C3RenderSet render, Display d) : base(z, col)
        {
            this.d = d;
            this.render = render;
            _isBitmap = Mathf.isSubClassOf(render.GetType(),typeof(C3BitmapRenderSet));
            this.watchRect = WatchRect;

        }
        public override bool CanPreDraw(Camera cam, DisplaySemaphores semaphores)
        {
            return base.CanPreDraw(cam,semaphores) && CanDraw(cam);
        }

        /// <summary>
        /// テキストなど事前描画が必要なやつを一気に処理する
        /// </summary>
        public override void PreDraw(Camera cam, DisplaySemaphores semaphores)
        {
            base.PreDraw(cam, semaphores);

            if (stopDraw == true) { return; }
            if (IsBitmap)
            {
                if (col.opa < 0)
                {
                    return;
                }
            }
            List<Task> tasks = new List<Task>();
            //cl=0でも呼び出される
            if (watchRect.world != null)
            {
                tasks.Add(Task.Run(() =>
                {
                    foreach (var a in watchRect.world.Ddic.getresult())
                    {
                        if (a.CanPreDraw(this,semaphores))
                        {
                            a.PreDraw(this, semaphores);
                        }

                    }
               }
                ));
            }
            foreach (var task in tasks) { task.Wait(); }
            tasks.Clear();

        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="inList">Z小さい順</param>
        /// <returns></returns>
        public List<List<Drawable>> getDrawTree(List<Drawable> inList)
        {
            var res = new List<List<Drawable>>();
            Rectangle r1 = new Rectangle(0);

            if(inList.Count==0)return res;

            res.Add(new List<Drawable>());
            res.Last().Add(inList.Last());
            inList.RemoveAt(inList.Count() - 1);
            List<Task> tasks=new List<Task>();
            while (inList.Count > 0)
            {
                var work = inList.Last();

                r1.settoRect(work.e);
                int setindex = -1;
                for (int i = res.Count - 1; i >= 0; i--)
                {
                    int ii = i;
                    tasks.Add(Task.Run(() =>
                    {
                        if (setindex < ii)
                        {
                            bool setted = false;
                            foreach (var a in res[ii])
                            {
                                Rectangle r2 = new Rectangle(0);
                                r2.settoRect(a.e);


                                if (Display.onHani(r1,r2) == true)
                                {
                                    setted = true;
                                    break;
                                }

                            }

                            if (setted == true)
                            {
                                setindex = Math.Max(ii, setindex);
                            }
                        }
                    }));
                }
                foreach (var a in tasks) 
                {
                    a.Wait();
                }
                tasks.Clear();
                {
                    if (setindex == -1)
                    {
                        res.First().Add(work);
                    }
                    else if (setindex + 1 >= res.Count)
                    {
                        res.Add(new List<Drawable>());
                        res.Last().Add(work);
                    }
                    else
                    {
                        res[setindex + 1].Add(work);
                    }
                }
                inList.RemoveAt(inList.Count() - 1);

            }
           // string debug = "";
           // foreach (var a in res) 
           // {
           //     debug += a.Count+",";
           // }
           //Debug.WriteLine("DAZEEEEEEEEEEEEEE!"+debug);
            return res;
        }
        public override void update(float cl)
        {
            //この中ではcl=0のとき呼び出されないやつとかある。
            base.update(cl);


            if (stopDraw == true) { return; }
            //cl=0でも呼び出される
            if (_isBitmap == true)
            {
                if (col.opa < 0) 
                {
                    return;
                }
                render.Render.BeginDraw();
            }
            if (_isBitmap == false)
            {
                if (col.opa != 0)
                {
                    render.Render.Clear(col);
                }
            }
            else //ビットマップの場合、背景は透明に。
            {
                render.Render.Clear(new ColorC(0,0,0,0));
            }
            if (watchRect.world != null)
            {


                var lis = watchRect.world.Ddic.getresult();

                var oks = new bool[lis.Count];

                List<Task> tasks = new List<Task>();

                int preI = 0;
                int range = Math.Max(lis.Count / 5,1);
                for (int i = range; i < lis.Count+range; i+=range)//描画判定を先に済ませる
                {
                    int preII = preI;
                    int ii = Math.Min(i,lis.Count);
                    tasks.Add(Task.Run(() =>
                    {
                        var camrect=new Shapes.Rectangle(0);
                        var drawrect = new Shapes.Rectangle(0);
                        for (int t = preII; t < ii ; t++)
                        {
                            oks[t] = lis[t].CanDraw2(this,camrect,drawrect);
                        }
                    }
                    ));
                    preI = i;
                }

                foreach (var task in tasks) { task.Wait(); }

                tasks.Clear();

                for (int i = lis.Count-1; i >= 0; --i)
                {
                    if (oks[i])
                    {
                        //lis[i].draw(this);
                    }
                    else
                    {
                        lis.RemoveAt(i);
                    }
                }


               // var tree = getDrawTree(new List<Drawable>(lis));
               // for (int treeIdx = tree.Count - 1; treeIdx >= 0; --treeIdx)
                {

                    //for (int t = 0; t < tree[treeIdx].Count; ++t)
                    for (int i = 0; i < lis.Count; ++i)
                    {
                       // int tI = treeIdx;
                       // int tt = t;
                       // tasks.Add(Task.Run(()=>{
                       //tree[tI][t].draw(this, this.d.Semaphores);
                        lis[i].draw(this, this.d.Semaphores);

                        if (HitboxVisible)
                            {
                                d.Semaphores.Draw.Wait();
                                render.Render.Transform = Matrix3x2.CreateRotation(0);
                                foreach (var e in watchRect.world.getEdic("HasHitbox"))
                                {
                                    foreach (var b in e.getcompos<Hitboxs.Hitbox>())
                                    {
                                        if (b.Hitteds.Count == 0)
                                        {
                                            DrawHitbox(b.HitShape, new ColorC(0, 0, 0.5f, 0.5f));

                                            DrawHitbox(b.preHitShape, new ColorC(0, 0.5f, 0, 0.5f));
                                        }
                                        else
                                        {
                                            DrawHitbox(b.HitShape, new ColorC(0, 0, 1f, 0.5f));
                                            DrawHitbox(b.preHitShape, new ColorC(0, 1f, 0, 0.5f));
                                        }
                                        var text = "tag:";
                                        foreach (var a in b.tag)
                                        {
                                            text += a + ",";
                                        }
                                        text += " filter:";
                                        foreach (var a in b.tagfilter)
                                        {
                                            text += a + ",";
                                        }
                                        DrawText(b.HitShape, text, 16, new ColorC(0, 0, 0, 1));
                                    }
                                }
                                d.Semaphores.Draw.Release();
                            }
                        //}));
                    }
                    foreach (var task in tasks) { task.Wait(); }

                    tasks.Clear();
                }


            }
            if (_isBitmap)
            {
                render.Render.EndDraw();
            }
        }
        protected void DrawEntity(Entity e)
        {
            var cam = this;
            var watch = cam.watchRect;
            {


                //  左上
                var upleft = camsoutai(cam, e.gettxy(0, 0));

                //0.5の中心
                var center = camsoutai(cam, e.gettxy(e.w / 2, e.h / 2));


                //回転の合計
                var rad = Mathf.toRadian(-watch.degree + e.degree);
                var a = Matrix3x2.CreateScale(1, 1);

                if (watch.mirror)
                {
                    a = Matrix3x2.Multiply(Matrix3x2.CreateScale(-1, 1), a);

                    a = Matrix3x2.Multiply(Matrix3x2.CreateTranslation(-Mathf.abs(watch.w) * 1, 0), a);
                }
                // Debug.WriteLine("wacthrect w "+watch.w+" upleft " +upleft.ToString());
                if (watch.w < 0)
                {
                    a = Matrix3x2.Multiply(Matrix3x2.CreateScale(-1, 1), a);

                }
                if (watch.h < 0)
                {
                    a = Matrix3x2.Multiply(Matrix3x2.CreateScale(1, -1), a);

                }

                a = Matrix3x2.Multiply(Matrix3x2.CreateRotation((float)rad, new Vector2(upleft.x, upleft.y)), a);


                if (e.mirror)
                {
                    a = Matrix3x2.Multiply(new Matrix3x2(-1, 0, 0, 1, 0, 0), a);
                    a = Matrix3x2.Multiply(Matrix3x2.CreateTranslation(-(upleft.x) * 2, 0), a);
                }
                if (e.w < 0)
                {
                    a = Matrix3x2.Multiply(new Matrix3x2(-1, 0, 0, 1, 0, 0), a);

                    a = Matrix3x2.Multiply(Matrix3x2.CreateTranslation(-(upleft.x) * 2, 0), a);
                }


                if (e.h < 0)
                {
                    a = Matrix3x2.Multiply(new Matrix3x2(1, 0, 0, -1, 0, 0), a);

                    a = Matrix3x2.Multiply(Matrix3x2.CreateTranslation(0, -(upleft.y) * 2), a);
                }



                render.Render.Transform = a;
            }


            using (var brh = this.render.Render.CreateSolidColorBrush(new ColorC(0, 0, 1, 0.5f)))
            {
                var upleft = camsoutai(cam, e.gettxy(0, 0));
                //wも、hも絶対値で四角形を作り、transformの所で反転させて折り合いをつける。

                var w = Mathf.sameSign((camsoutai(cam, e.gettxy(e.w, 0)) - upleft).length, e.w * 0 + 1);
                var h = Mathf.sameSign((camsoutai(cam, e.gettxy(0, e.h)) - upleft).length, e.h * 0 + 1);


                var rect = new RectangleF(upleft.x, upleft.y, w, h);
                render.Render.FillRectangle(rect, brh);
                //render.DrawLine(new PointF(rect.Left, rect.Top), new PointF(rect.Right, rect.Top/2+rect.Bottom/2),brh,20);
                //render.DrawLine(new PointF(rect.Left, rect.Bottom), new PointF(rect.Right, rect.Top / 2 + rect.Bottom / 2), brh, 20);

                //render.DrawLine(new PointF(rect.Left, rect.Top), new PointF(rect.Left, rect.Bottom), brh, 20);
            }
        }

        protected void DrawHitbox(Shape e,ColorC col)
        {
            var cam = this;
            var watch = cam.watchRect;
            {


                //  左上
                var upleft = camsoutai(cam, e.gettxy(0, 0));

                //0.5の中心
                var center = camsoutai(cam, e.gettxy(e.w / 2, e.h / 2));


                //回転の合計
                var rad = Mathf.toRadian(-watch.degree + e.degree);
                var a = Matrix3x2.CreateScale(1, 1);

                if (watch.mirror)
                {
                    a = Matrix3x2.Multiply(Matrix3x2.CreateScale(-1, 1), a);

                    a = Matrix3x2.Multiply(Matrix3x2.CreateTranslation(-Mathf.abs(watch.w) * 1, 0), a);
                }
                // Debug.WriteLine("wacthrect w "+watch.w+" upleft " +upleft.ToString());
                if (watch.w < 0)
                {
                    a = Matrix3x2.Multiply(Matrix3x2.CreateScale(-1, 1), a);

                }
                if (watch.h < 0)
                {
                    a = Matrix3x2.Multiply(Matrix3x2.CreateScale(1, -1), a);

                }

                a = Matrix3x2.Multiply(Matrix3x2.CreateRotation((float)rad, new Vector2(upleft.x, upleft.y)), a);


                if (e.w < 0)
                {
                    a = Matrix3x2.Multiply(new Matrix3x2(-1, 0, 0, 1, 0, 0), a);

                    a = Matrix3x2.Multiply(Matrix3x2.CreateTranslation(-(upleft.x) * 2, 0), a);
                }


                if (e.h < 0)
                {
                    a = Matrix3x2.Multiply(new Matrix3x2(1, 0, 0, -1, 0, 0), a);

                    a = Matrix3x2.Multiply(Matrix3x2.CreateTranslation(0, -(upleft.y) * 2), a);
                }



                render.Render.Transform = a;
            }


            using (var brh = this.render.Render.CreateSolidColorBrush(col))
            {
                var upleft = camsoutai(cam, e.gettxy(0, 0));
                //wも、hも絶対値で四角形を作り、transformの所で反転させて折り合いをつける。

                var w = Mathf.sameSign((camsoutai(cam, e.gettxy(e.w, 0)) - upleft).length, e.w * 0 + 1);
                var h = Mathf.sameSign((camsoutai(cam, e.gettxy(0, e.h)) - upleft).length, e.h * 0 + 1);


                var rect = new RectangleF(upleft.x, upleft.y, w, h);
                render.Render.FillRectangle(rect, brh);
                //render.DrawLine(new PointF(rect.Left, rect.Top), new PointF(rect.Right, rect.Top/2+rect.Bottom/2),brh,20);
                //render.DrawLine(new PointF(rect.Left, rect.Bottom), new PointF(rect.Right, rect.Top / 2 + rect.Bottom / 2), brh, 20);

                //render.DrawLine(new PointF(rect.Left, rect.Top), new PointF(rect.Left, rect.Bottom), brh, 20);
            }
        }

        protected void DrawText(Shape e,string text,int size, ColorC col)
        {
            var cam = this;
            var watch = cam.watchRect;
            {


                //  左上
                var upleft = camsoutai(cam, e.gettxy(0, 0));

                //0.5の中心
                var center = camsoutai(cam, e.gettxy(e.w / 2, e.h / 2));


                //回転の合計
                var rad = Mathf.toRadian(-watch.degree + e.degree);
                var a = Matrix3x2.CreateScale(1, 1);

                if (watch.mirror)
                {
                    a = Matrix3x2.Multiply(Matrix3x2.CreateScale(-1, 1), a);

                    a = Matrix3x2.Multiply(Matrix3x2.CreateTranslation(-Mathf.abs(watch.w) * 1, 0), a);
                }
                // Debug.WriteLine("wacthrect w "+watch.w+" upleft " +upleft.ToString());
                if (watch.w < 0)
                {
                    a = Matrix3x2.Multiply(Matrix3x2.CreateScale(-1, 1), a);

                }
                if (watch.h < 0)
                {
                    a = Matrix3x2.Multiply(Matrix3x2.CreateScale(1, -1), a);

                }

                a = Matrix3x2.Multiply(Matrix3x2.CreateRotation((float)rad, new Vector2(upleft.x, upleft.y)), a);


                if (e.w < 0)
                {
                    a = Matrix3x2.Multiply(new Matrix3x2(-1, 0, 0, 1, 0, 0), a);

                    a = Matrix3x2.Multiply(Matrix3x2.CreateTranslation(-(upleft.x) * 2, 0), a);
                }


                if (e.h < 0)
                {
                    a = Matrix3x2.Multiply(new Matrix3x2(1, 0, 0, -1, 0, 0), a);

                    a = Matrix3x2.Multiply(Matrix3x2.CreateTranslation(0, -(upleft.y) * 2), a);
                }



                render.Render.Transform = a;
            }


            using (var brh = this.render.Render.CreateSolidColorBrush(col))
            {
                var upleft = camsoutai(cam, e.gettxy(0, 0));
                //wも、hも絶対値で四角形を作り、transformの所で反転させて折り合いをつける。

                var w = Mathf.sameSign((camsoutai(cam, e.gettxy(e.w, 0)) - upleft).length, e.w * 0 + 1);
                var h = Mathf.sameSign((camsoutai(cam, e.gettxy(0, e.h)) - upleft).length, e.h * 0 + 1);


                var rect = new RectangleF(upleft.x, upleft.y, w, h);

                var fa = Vortice.DirectWrite.DWrite.DWriteCreateFactory<IDWriteFactory>();
                var fom = fa.CreateTextFormat("MS UI Gothic", FontWeight.Light, Vortice.DirectWrite.FontStyle.Normal, size);

                render.Render.DrawText(text,fom,rect, brh);
                //render.DrawLine(new PointF(rect.Left, rect.Top), new PointF(rect.Right, rect.Top/2+rect.Bottom/2),brh,20);
                //render.DrawLine(new PointF(rect.Left, rect.Bottom), new PointF(rect.Right, rect.Top / 2 + rect.Bottom / 2), brh, 20);

                //render.DrawLine(new PointF(rect.Left, rect.Top), new PointF(rect.Left, rect.Bottom), brh, 20);
            }
        }
        ~Camera()
        {
            //d.removeCamera(this);//いらないよね？
            if (_isBitmap==true)
            {
                if (Mathf.isSubClassOf(render.GetType(), typeof(C3BitmapRenderSet)))
                {
                    d.BackBitMapRenderSet((C3BitmapRenderSet)render);
                }
                d.removeCamera(this);
            }
        }
        public override bool CanDraw(Camera cam)
        {
            // 自身には映らない
            if (this==cam) { return false; }
            return base.CanDraw(cam);
        }

        override public void draw(Camera cam,DisplaySemaphores semaphores)
        {
            if (_isBitmap)
            {
                BitmapInterpolationMode mode;
                if (linear == true)
                {
                    mode = BitmapInterpolationMode.Linear;
                }
                else
                {
                    mode = BitmapInterpolationMode.NearestNeighbor;
                }
                {
                    semaphores.Draw.Wait();

                    var render = cam.render;
                    render.Render.Transform = rectTrans(cam);
                    render.Render.DrawBitmap(Brender.Bitmap, rectRectF(cam), col.opa, mode, source);

                    semaphores.Draw.Release();
                }
            }
        }
        
        /// <summary>
        /// ビットマップ全体
        /// </summary>
        /// <returns></returns>
        protected RawRectF source { get { return new RawRectF(0, 0, render.Render.Size.Width, render.Render.Size.Height); } }
    }
    public class DisplaySemaphores
    {
        public SemaphoreSlim Draw = new SemaphoreSlim(1, 1);
        public SemaphoreSlim TextRender = new SemaphoreSlim(1, 1);
        /// <summary>
        /// 事前描画に使える残りコスト
        /// </summary>
        public float PredrawCost = 1;
    }
    public class Display
    {
        #region textureLoader

        public void setupTextureLoader()
        {
            texs.Clear();
            Dictionary<string, System.Drawing.Color> basebitnames = new Dictionary<string, System.Drawing.Color>
                {
                    {"red",System.Drawing.Color.Red },{"blue",System.Drawing.Color.Blue },{"green",System.Drawing.Color.Green },
                    {"white",System.Drawing.Color.White },{"gray",System.Drawing.Color.Gray },{"black",System.Drawing.Color.Black },
                    {"yellow",System.Drawing.Color.Yellow },{"cyan",System.Drawing.Color.Cyan },{"purple",System.Drawing.Color.Purple },
                    {"aqua",System.Drawing.Color.Aqua },{"brown",System.Drawing.Color.Brown },{"crimson",System.Drawing.Color.Crimson },
                    {"pink",System.Drawing.Color.Pink },{"orange",System.Drawing.Color.Orange },{"indigo",System.Drawing.Color.Indigo },
                { "paper",System.Drawing.Color.FromArgb(230,230,230)}

                ,{"trans",System.Drawing.Color.FromArgb(0,0,0,0) }

                };
            foreach (var a in basebitnames)
            {
                registBit(a.Key, a.Value);
            }
            //nothingを作る
            {
                CreateBitmapSS.Wait();
                int stride = 3 * sizeof(int);
                using (var tempStream = new DataStream(stride * 3, true, true))
                {
                    List<Color> cols = new List<Color>
                    {
                    Color.FromArgb(255,255,255),Color.FromArgb(128,128,128),Color.FromArgb(255,0,0),
                    Color.FromArgb(255, 0 ,255),Color.FromArgb(0,255,0)    ,Color.FromArgb(255,255,0),
                    Color.FromArgb(0,0,255)    ,Color.FromArgb(0  ,255,255),Color.FromArgb(0,0,0)
                    };
                    for (int i = 0; i < 9; i++)
                    {
                        var color = cols[i];
                        int rgba = color.R | (color.G << 8) | (color.B << 16) | (color.A << 24);
                        tempStream.Write(rgba);
                    }
                    var bitmapProperties = new BitmapProperties(new PixelFormat(Vortice.DXGI.Format.R8G8B8A8_UNorm, AlphaMode.Premultiplied));

                    registBmp(FileMan.c_nothing, render.Render.CreateBitmap(new System.Drawing.Size(3, 3), tempStream.BasePointer, sizeof(int), bitmapProperties));

                }
                CreateBitmapSS.Release();
            }
        }
        //画像を読み込むとき、透明とみなす色。
        public Color transColor = Color.FromArgb(0, 254, 254);

        /// <summary>
        /// 読み込んだテクスチャーを保存しとく
        /// </summary>
        Dictionary<string, ID2D1Bitmap> texs = new Dictionary<string, ID2D1Bitmap>();



        /// <summary>
        /// texsに色のついたビットを追加する。
        /// </summary>
        /// <param name="bitname">bitname+"bit"</param>
        /// <param name="color">色</param>
        private void registBit(string bitname, System.Drawing.Color color)
        {
            using (var tempStream = new DataStream(1, true, true))
            {
                CreateBitmapSS.Wait();
                int rgba = color.R | (color.G << 8) | (color.B << 16) | (color.A << 24);
                tempStream.Write(rgba);
                var bitmapProperties = new BitmapProperties(new PixelFormat(Vortice.DXGI.Format.R8G8B8A8_UNorm, AlphaMode.Premultiplied));
                registBmp(bitname + "bit", render.Render.CreateBitmap(new System.Drawing.Size(1, 1), tempStream.BasePointer, sizeof(int), bitmapProperties));
                CreateBitmapSS.Release();
            }

        }

        /// <summary>
        /// bmpをtexsに登録する
        /// </summary>
        /// <param name="name"></param>
        /// <param name="bmp"></param>
        /// <param name="dispouwagaki">同じ名前のbmpを登録するときdisposeするか。Renderからのbmpを登録してる場所にはfalseじゃないとだめ</param>
        public void registBmp(string name, ID2D1Bitmap bmp, bool dispouwagaki = true)
        {
            {
                name = FileMan.slashFormat(name);
                name = FileMan.bmpExtention(name);
            }

            if (texs.ContainsKey(name))
            {

                if (dispouwagaki) texs[name]?.Dispose();
                texs[name] = bmp;
            }
            else
            {
                //if (bmp != null) Console.WriteLine(bmp.PixelSize.ToString());
                Debug.WriteLine(name + " load sitao!");
                texs.Add(name, bmp);
            }
        }


        /// <summary>
        /// bmpがnullか調べる
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        static public bool bmpisnull(ID2D1Bitmap bmp)
        {

            return bmp == null;
        }


        private SemaphoreSlim CreateBitmapSS = new SemaphoreSlim(1, 1);

        /// <summary>
        /// bitmapテクスチャーを読み込む。既に読み込んでいた場合は読み込まずに返す。
        /// .bmpはつけてもつけなくてもいい
        /// </summary>
        /// <param name="file">.\tex\に続くファイルパス</param>
        /// <param name="reset">強制的に再読み込みする</param>
        /// <returns>clmcolを透明にしたビットマップ</returns>
        public ID2D1Bitmap ldtex(string file, bool reset = false)
        {
            {
                file = FileMan.slashFormat(file);
                file = FileMan.bmpExtention(file);
            }

            if (!texs.ContainsKey(file) || reset)
            {
                string path = FileMan.s_rootpath + @"tex\" + file;
                if (!File.Exists(path))
                {
                    Debug.WriteLine("texture " + path + " not exists");
                    registBmp(file, null);
                    return texs[FileMan.bmpExtention(FileMan.c_nothing)];
                }

                // System.Drawing.Imageを使ってファイルから画像を読み込む
                {
                    using (var bitmap = (System.Drawing.Bitmap)System.Drawing.Image.FromFile(path))
                    {
                        // BGRA から RGBA 形式へ変換する
                        // 1行のデータサイズを算出
                        int stride = bitmap.Width * sizeof(int);
                        using (var tempStream = new DataStream(bitmap.Height * stride, true, true))
                        {
                            // 読み込み元のBitmapをロックする
                            var sourceArea = new System.Drawing.Rectangle(0, 0, bitmap.Width, bitmap.Height);
                            var bitmapData = bitmap.LockBits(sourceArea, System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);

                            // 変換処理
                            for (int y = 0; y < bitmap.Height; y++)
                            {
                                int offset = bitmapData.Stride * y;
                                for (int x = 0; x < bitmap.Width; x++)
                                {

                                    // 1byteずつデータを読み込む
                                    byte B = Marshal.ReadByte(bitmapData.Scan0, offset++);
                                    byte G = Marshal.ReadByte(bitmapData.Scan0, offset++);
                                    byte R = Marshal.ReadByte(bitmapData.Scan0, offset++);
                                    byte A = Marshal.ReadByte(bitmapData.Scan0, offset++);
                                    //Console.WriteLine(B + " " + G + " " + R + " " + A);
                                    byte a = 0;
                                    //透明
                                    int gaba = a | (a << 8) | (a << 16) | (a << 24);
                                    //tempStream.Write(gaba);


                                    int rgba = R | (G << 8) | (B << 16) | (A << 24);
                                    if (R == transColor.R && G == transColor.G && B == transColor.B) tempStream.Write(gaba);
                                    else
                                        tempStream.Write(rgba);


                                }
                            }
                            // 読み込み元のBitmapのロックを解除する
                            bitmap.UnlockBits(bitmapData);
                            tempStream.Position = 0;

                            // 変換したデータからBitmapを生成して返す
                            CreateBitmapSS.Wait();
                            var size = new System.Drawing.Size(bitmap.Width, bitmap.Height);
                            var bitmapProperties = new BitmapProperties(new PixelFormat(Vortice.DXGI.Format.R8G8B8A8_UNorm, AlphaMode.Premultiplied));

                            var result = render.Render.CreateBitmap(size, tempStream.BasePointer, stride, bitmapProperties);
                            registBmp(file, result);
                            CreateBitmapSS.Release();
                        }
                    }
                }

            }
            // Console.WriteLine(texs.Count() + "texcount");
            return texs[file];
        }
        /// <summary>
        /// テクスチャーの大きさだけ取得する
        /// </summary>
        /// <param name="file">.\tex\に続くファイルパス</param>
        /// <param name="reset">強制的に再読み込みする</param>
        /// <returns>大きさ</returns>
        public FXY texSize(string file, bool reset = false)
        {
            var tex = ldtex(file, reset);
            if (tex == null)
            {
                return new FXY(0, 0);
            }
            return new FXY(tex.Size.Width, tex.Size.Height);
        }
        #endregion


        /// <summary>
        /// カメラの標準の名前
        /// </summary>
        public const string CameraName = "Camera";
        /// <summary>
        /// カメラのWatchRectの標準の名前
        /// </summary>
        public const string WatchRectName = "WatchRect";
        public C3RenderSet render { get { return _render; } }
        C3RenderSet _render;


        /// <summary>
        /// スクリーンショットに使うレンダー      
        /// </summary>
        C3BitmapRenderSet _SCSRender;


        /// <summary>
        /// Textの一次的な描画に使うレンダーに使うレンダー      
        /// </summary>
        C3BitmapRenderSet _TextRender;

        /// <summary>
        /// Textの背景の一次的な描画に使うレンダーに使うレンダー      
        /// </summary>
        C3BitmapRenderSet _TextRenderBack;

        /// <summary>
        /// 画像のブレンドに一次的に使うレンダーに使うレンダー      
        /// </summary>
        C3BitmapRenderSet _BlendRender;


        ID2D1Factory fac;
        public readonly float resol;
        public float width { get { return _render.Render.Size.Width; } }
        public float height { get { return _render.Render.Size.Height; } }

        public Display(ContainerControl f, float resolution)
        {
            resol = resolution;
            D2D1.D2D1CreateFactory<ID2D1Factory>(Vortice.Direct2D1.FactoryType.SingleThreaded, out fac);
            var renpro = new RenderTargetProperties();
            var hrenpro = new HwndRenderTargetProperties();
            hrenpro.Hwnd = f.Handle;
            var wi = f.ClientSize.Width;
            var hei = f.ClientSize.Height;
            System.Drawing.Size si = new System.Drawing.Size((int)(wi * resolution), (int)(hei * resolution));
            hrenpro.PixelSize = si;
            _render = new C3RenderSet(fac.CreateHwndRenderTarget(renpro, hrenpro));


            var fom = new Vortice.DCommon.PixelFormat();
            _SCSRender = new C3BitmapRenderSet(render.Render.CreateCompatibleRenderTarget(si, si
                , fom
                , CompatibleRenderTargetOptions.GdiCompatible));

            var TextRSize = new System.Drawing.Size((int)((wi + hei) * resolution)*3, (int)((wi + hei) * resolution)*6);
            {
                _TextRender = new C3BitmapRenderSet(render.Render.CreateCompatibleRenderTarget(TextRSize, TextRSize
                    , fom
                    , CompatibleRenderTargetOptions.GdiCompatible));

                _TextRender.BitmapRender.BeginDraw();

                _TextRender.BitmapRender.Clear(new ColorC(1, 0, 0, 1));//異常チェック用に赤に塗っとく
                _TextRender.BitmapRender.EndDraw();
            }
            {
                _TextRenderBack = new C3BitmapRenderSet(render.Render.CreateCompatibleRenderTarget(TextRSize, TextRSize
                    , fom
                    , CompatibleRenderTargetOptions.GdiCompatible));

                _TextRenderBack.BitmapRender.BeginDraw();

                _TextRenderBack.BitmapRender.Clear(new ColorC(1, 0, 0, 1));//異常チェック用に赤に塗っとく
                _TextRenderBack.BitmapRender.EndDraw();
            }
            _BlendRender = new C3BitmapRenderSet(render.Render.CreateCompatibleRenderTarget(TextRSize, TextRSize
                , fom
                , CompatibleRenderTargetOptions.GdiCompatible));
            
            setupTextureLoader();

            _textRenderers= new TextRendererMemory(TextRSize.Width, TextRSize.Height, this,_TextRender,_TextRenderBack);
        }

        /// <summary>
        /// 新しくビットマップレンダーを作る
        /// </summary>
        /// <returns>必ず返すように！</returns>
        internal C3BitmapRenderSet GetBitMapRenderSet()
        {
            //残ってないときに作成
            if (BitmapCameraRenderSetTaiki.Count == 0) {
                var fom = new Vortice.DCommon.PixelFormat();

                var TextRSize = new System.Drawing.Size((int)((_render.Render.Size.Width)) , (int)((_render.Render.Size.Height)) );
                var tempRender = new C3BitmapRenderSet(render.Render.CreateCompatibleRenderTarget(TextRSize, TextRSize
                    , fom
                    , CompatibleRenderTargetOptions.GdiCompatible));
                BitmapCameraRenderSetTaiki.Add(tempRender);
                BitmapCameraRenderSet.Add(tempRender);
            }
            var res = BitmapCameraRenderSetTaiki[0];
            BitmapCameraRenderSetTaiki.RemoveAt(0);
            return res;
        }

        /// <summary>
        /// ビットマップレンダーを返す
        /// </summary>
        /// <param name="back">返すときはしょうめつするとき！</param>
        internal void BackBitMapRenderSet(C3BitmapRenderSet back)
        {
            BitmapCameraRenderSetTaiki.Add(back);
        }

        List<CP<Camera>> cameras = new List<CP<Camera>>();

        /// <summary>
        /// 画像を作るカメラのレンダーを貯めておく
        /// </summary>
        List<C3BitmapRenderSet> BitmapCameraRenderSet=new List<C3BitmapRenderSet>();

        /// <summary>
        /// 画像を作るカメラのレンダーのもう待機に入ってて仕える奴等
        /// </summary>
        List<C3BitmapRenderSet> BitmapCameraRenderSetTaiki = new List<C3BitmapRenderSet>();
        /// <summary>
        /// 画面に直接描画するカメラを作る。Cameraが追加されてるEntityはマジどうでもいい
        /// </summary>
        /// <param name="backcolor"></param>
        /// <returns></returns>
        private Camera makeCamera(Entity Watchrect, ColorC backcolor)
        {
            Entity back = Entity.make2(0, 0, render.Render.Size.Width, render.Render.Size.Height, name: CameraName);
            CP<Camera> res;
            res = Component.ToPointer(new Camera(Watchrect, 0, backcolor, render, this));
            res.add(back);

            cameras.Add(res);

            return res.c;
        }

        /// <summary>
        /// 画面に直接描画するカメラを作る。Watchrectはあとでworldに追加してね。Cameraが追加されてるEntityはマジどうでもいい
        /// </summary>
        /// <returns></returns>
        public Camera makeCamera(ColorC backcolor)
        {
            Entity Watchrect = Entity.make2(0, 0, render.Render.Size.Width / resol, render.Render.Size.Height / resol, name: WatchRectName);

            return makeCamera(Watchrect, backcolor);
        }
        /// <summary>
        /// ワールドにおくカメラを返す。
        /// </summary>
        /// <param name="backcolor"></param>
        /// <returns></returns>
        public CP<Camera> makeBitmapCamera(ColorC backcolor) 
        {
            Entity Watchrect = Entity.make2(0, 0, render.Render.Size.Width / resol, render.Render.Size.Height / resol, name: WatchRectName);

            Entity back = Entity.make2(0, 0, render.Render.Size.Width, render.Render.Size.Height, name: CameraName);
            CP<Camera> res;
            res = Component.ToPointer(new Camera(Watchrect, 0, backcolor, GetBitMapRenderSet(), this));
            res.add(back);

            //ついかしないとPreDrawができない　　
            //cameras.Add(res);
            return res;

        }

        /// <summary>
        /// Cameraをdisplayの雑な管理から外す
        /// </summary>
        /// <param name="c"></param>
        /// <returns></returns>
        public bool removeCamera(Camera c)
        {
            for (int i = cameras.Count - 1; i >= 0; --i) 
            {
                if (cameras[i].c == c)
                {
                    cameras.RemoveAt(i);
                    return true;
                }
            }
            return false;   
        }
        public void clearCamera()
        {
            cameras.Clear();
        }

        /// <summary>
        /// カメラを描画(Updateもするよあんま意味ないけど)する。カメラごとの描画順は雑。
        /// </summary>
        /// <param name="cl">カメラのフレームスピード</param>
        /// <param name="cameras">描画するカメラ。このカメラはWorldに所属していない方がいい。(二重にUpdateされちゃうし)<br></br>
        /// また、Cameraはもちろんこのdisplayから創出された画面用のカメラ</param>
        /// <param name="AddCameras">追加で描画するカメラ 順番通りになる</param>
        public void draw(float cl = 1, List<CP<Camera>> AddCameras = null)
        {
            //Stopwatch stopwatch = new Stopwatch();
            //stopwatch.Start();
            
            ThreadNum = 0;
            PreDraw(cl,AddCameras);
            //stopwatch.Stop();
            //Debug.WriteLine("DisplayDraw::timeA:: " + stopwatch.Elapsed.TotalMilliseconds);
            //stopwatch.Reset();
            //stopwatch.Start();

            render.Render.BeginDraw();

            foreach (CP<Camera> a in new List<CP<Camera>>(cameras))
            {
                if (a.c.watchRect.added && a.c.IsBitmap==false)
                {
                    a.c.e.update(cl);
                }

            }
            //stopwatch.Stop();
            //Debug.WriteLine("DisplayDraw::timeB:: " + stopwatch.Elapsed.TotalMilliseconds);
            //stopwatch.Reset();
            //stopwatch.Start();
            if (AddCameras != null)
            {
                foreach (CP<Camera> a in AddCameras)
                {
                    if (a.c.watchRect.added)
                    {
                        a.c.e.update(cl);
                    }
                }
            }
            render.Render.EndDraw();
            //stopwatch.Stop();
            //Debug.WriteLine("DisplayDraw::timeC:: "+stopwatch.Elapsed.TotalMilliseconds);

        }

        static public int ThreadNum = 0;

        //事前描画のセマフォア
        internal DisplaySemaphores Semaphores =new DisplaySemaphores();

        /// <summary>
        /// テキストのやつなど、事前に描画が必要なやつなどをまとめて処理する
        /// </summary>
        /// <param name="cl"></param>
        protected void PreDraw(float cl, List<CP<Camera>> AddPredraws = null)
        {

            //ここでテキストレンダラーを処理
            {
                var keys = new List<ITextRendererAble>(textRendererRequests.Keys);
                for (int i = keys.Count - 1; i >= 0; i--)
                {
                    if (textRendererRequests[keys[i]].IsCanceled || textRendererRequests[keys[i]].IsFaulted || textRendererRequests[keys[i]].IsCompleted)
                    {
                        textRendererRequests.Remove(keys[i]);
                    }
                }
            }
            _TextRender.BitmapRender.BeginDraw();
            _TextRenderBack.BitmapRender.BeginDraw();

            Semaphores.PredrawCost = 1;
            foreach (var a in new List<CP<Camera>>(cameras))
            {
                a.c.PreDraw(a, Semaphores);
            }
            if (AddPredraws != null)
            {
                foreach (var a in AddPredraws)
                {
                    a.c.PreDraw(a, Semaphores);
                }
            }
            /*
            //ここで占有地を解放 もう開放はしない。ガベージコレクタに回収させ、回収されたのは自動的に消す。
            for (int i = textRenderersRemove.Count - 1; i >= 0; i--)
            {

                //Debug.WriteLine(Text + " Drawed!");
                //  Text+= "\n->"+rendZone.gettxy(0, 0) + " :TO: " + rendZone.gettxy(rendZone.w, rendZone.h);
                var Clip = (RawRectF)textRenderersRemove[i].rendZone;

                Clip = new RawRectF(Clip.Left - 1, Clip.Top - 1, Clip.Right + 1, Clip.Bottom + 1);



                textRenderersRemove[i].render.BitmapRender.PushAxisAlignedClip(Clip, AntialiasMode.PerPrimitive);
                textRenderersRemove[i].render.BitmapRender.Transform = Matrix3x2.CreateTranslation(0, 0);

                textRenderersRemove[i].renderBack.BitmapRender.PushAxisAlignedClip(Clip, AntialiasMode.PerPrimitive);
                textRenderersRemove[i].renderBack.BitmapRender.Transform = Matrix3x2.CreateTranslation(0, 0);

                float R = 0, G = 0.98f, B = 0.0f;
                {

                    //render.Clear(new ColorC(FileMan.whrandhani(R), FileMan.whrandhani(G), FileMan.whrandhani(B)
                    //    , 0.5f));
                    textRenderersRemove[i].render.BitmapRender.Clear(new ColorC(R, G, B, 1));

                    textRenderersRemove[i].renderBack.BitmapRender.Clear(new ColorC(R, G, B, 1));
                }

                textRenderersRemove[i].render.BitmapRender.PopAxisAlignedClip();
                textRenderersRemove[i].renderBack.BitmapRender.PopAxisAlignedClip();

                textRenderers.Remove(textRenderersRemove[i]);
                textRenderersRemove.RemoveAt(i);
            }*/

            _TextRender.BitmapRender.EndDraw();
            _TextRenderBack.BitmapRender.EndDraw();

          
        }
        /// <summary>
        /// このカメラのスクショをとる
        /// <param name="cam">描画するカメラ。</param>
        /// </summary>
        public void ShotThisScreen(Camera cam)
        {
            var Size = render.Render.PixelSize;
            //サイズの違いでバグる可能性あり！！！丸めてどうにかしたが、画質の値によっては今後もやばいぞ！

            if (cam.render == render)
            {
                cam.render = _SCSRender;
            }
            
            
            _SCSRender.Render.BeginDraw();
            draw(0,new List<CP<Camera>> { new CP<Camera>(cam) });
            _SCSRender.Render.EndDraw();
            if (cam.render == _SCSRender)
            {
                cam.render = render;
            }
            screenShot(_SCSRender,render);
            //screenShot(_TextRender,render);
            //screenShot(_TextRenderBack, render);
            //screenShot(_BlendRender);
            //screenShot(_BlendRender2);
        }
        /// <summary>
        /// ビットマップを->扱いやすい形に変える
        /// </summary>
        /// <param name="image"></param>
        /// <param name="renderTarget"></param>
        /// <param name="zone">変換する領域。nullで全部</param>
        /// <returns></returns>
        static public List<List<ColorC>> GetPixels(C3BitmapRenderSet image, Rectangle zone = null)
        {

            //image.Bitmap1.CopyFromBitmap(image.BitmapRender.Bitmap);

            image.Bitmap1.CopyFromBitmap(image.Render.CreateSharedBitmap(image.BitmapRender.Bitmap
                , new BitmapProperties(image.BitmapRender.PixelFormat)));


            var BitmapMap = image.Bitmap1.Map(MapOptions.Read);

            var size = (BitmapMap.Pitch * image.BitmapRender.PixelSize.Height);
            byte[] bytes = new byte[size];
            Marshal.Copy(BitmapMap.Bits, bytes, 0, size);


            //bitmap1.Unmap();
            //bitmap1.Dispose();
            //bitmap1.Release();

            //bitmap1.Dispose();
            var res = new List<List<ColorC>>();

            if (zone == null)
            {
                zone = new Rectangle(0, 0, image.BitmapRender.PixelSize.Width, image.BitmapRender.PixelSize.Height);
            }

            for (int y = (int)zone.y; y < image.BitmapRender.PixelSize.Height && y < zone.y + zone.h; y++)
            {
                res.Add(new List<ColorC>());
                var yy = y;

                for (int x = (int)zone.x; x < image.BitmapRender.PixelSize.Width && x < zone.x + zone.w; x++)
                {
                    var position = BitmapMap.Pitch * yy + x * (BitmapMap.Pitch / image.BitmapRender.PixelSize.Width);
                    var c = new ColorC(bytes[position + 2] / 255f, bytes[position + 1] / 255f
                        , bytes[position + 0] / 255f, bytes[position + 3] / 255f);
                    res[yy - (int)zone.y].Add(c);

                }
            }

            image.Bitmap1.Unmap();
            return res;
        }



        /// <summary>
        /// 画面のスクリーンショットを取る。effectcharaがぶれるバグあり！
        /// </summary>
        /// <param name="h">保存する表示マン</param>
        /// <param name="format">保存フォーマット</param>
        /// <param name="addname">追加で付ける名前</param>
        static public void screenShot(C3BitmapRenderSet bt,C3RenderSet renderset, string format = "png", string addname = "")
        {
            /*
            var bt = h.render.CreateCompatibleRenderTarget(size, CompatibleRenderTargetOptions.None);
            //  var bt = new ID2D1BitmapRenderTarget(bm.NativePointer);


            h.hyoji2(bt, 0, true, true, false, false, true);
            */

            string dir = FileMan.s_rootpath + @"shots\";

            if (Directory.Exists(dir))
            {
            }
            else
            {
                Directory.CreateDirectory(dir);
            }


            var pxs = GetPixels(bt);

            var size = new Size(pxs[0].Count, pxs.Count);

            var save = new Bitmap(size.Width, size.Height);

            //Console.WriteLine(size.Width + " a:ga:la " + size.Height);
            //  Console.WriteLine(bt.Size.Width + " a:ga:la " + bt.Size.Height);
            for (int y = 0; y < size.Height; y++)
            {
                string r = "";
                for (int x = 0; x < size.Width; x++)
                {
                    //  Console.WriteLine(pxs[y][x].A+" al:skfa :");
                    save.SetPixel(x, y, System.Drawing.Color.FromArgb((byte)((pxs[y][x].opa) * 255)
                        , (byte)(pxs[y][x].r * 255), (byte)(pxs[y][x].g * 255), (byte)(pxs[y][x].b * 255))
                        );
                    /*
                    r = (byte)((pxs[y][x].opa) * 255) + " A "
                        + (byte)(pxs[y][x].r * 255) + " R "
                        + (byte)(pxs[y][x].g * 255) + " G "
                        + (byte)(pxs[y][x].b * 255) + " B ";
                */}
                //Debug.WriteLine(r);
            }
            string name = addname + DateTime.Now.ToString() + "." + format;

            name = name.Replace("/", "_");
            name = name.Replace(" ", "_");
            name = name.Replace(":", "_");
            Debug.WriteLine(dir + name + "SHOT");
            save.Save(dir + name);


        }

        /// <summary>
        /// 高速正確四角形の当たり判定(degree0の四角)
        /// </summary>
        /// <param name="r"></param>
        /// <param name="x"></param>
        /// <param name="y"></param>
        /// <returns></returns>
        public static bool onHani(Rectangle r, float x, float y)
        {
            if ((r.x <= x && x <= r.x + r.w)
                && (r.y <= y && y <= r.y + r.h))
            {
                return true;
            }
            return false;
        }
        /// <summary>
        /// 高速正確四角形の当たり判定(degree0の四角)
        /// </summary>
        /// <param name="r"></param>
        /// <param name="x"></param>
        /// <param name="y"></param>
        /// <returns></returns>
        public static bool onHani(Rectangle r, float x, float y, float x2, float y2)
        {
            if (onHani(r, x, y)) return true;
            if (onHani(r, x2, y2)) return true;

            if (Shape.crosses(r.x, r.y, r.x + r.w, r.y, x, y, x2, y2)) return true;
            if (Shape.crosses(r.x + r.w, r.y, r.x + r.w, r.y + r.h, x, y, x2, y2)) return true;
            if (Shape.crosses(r.x + r.w, r.y + r.h, r.x, r.y + r.h, x, y, x2, y2)) return true;
            if (Shape.crosses(r.x, r.y + r.h, r.x, r.y, x, y, x2, y2)) return true;

            return false;
        }
        /// <summary>
        /// 高速正確四角形の当たり判定(degree0の四角)
        /// </summary>
        /// <param name="r"></param>
        /// <returns></returns>
        public static bool onHani(Rectangle r, Rectangle r2)
        {
            if (onHani(r, r2.x       , r2.y       , r2.x + r2.w, r2.y)) return true;
            if (onHani(r, r2.x + r2.w, r2.y       , r2.x + r2.w, r2.y + r2.h)) return true;
            if (onHani(r, r2.x + r2.w, r2.y + r2.h, r2.x       , r2.y + r2.h)) return true;
            if (onHani(r, r2.x       , r2.y + r2.h, r2.x       , r2.y)) return true;

            return false;
        }

        //List<WeakReference<TextRenderer>> _textRenderers = new List<WeakReference<TextRenderer>>();
        TextRendererMemory _textRenderers;
        Dictionary<ITextRendererAble, Task> textRendererRequests = new Dictionary<ITextRendererAble, Task>();
        SemaphoreSlim MakeTextRendererSemaphore =new SemaphoreSlim(1);
        /// <summary>
        /// テキスト描画用の奴の数
        /// </summary>
        public int TextRenderesNum { get { return _textRenderers.Count; } }
        internal TextRenderer makeTextRenderer(ITextRendererAble target, float w, float h)
        {
            if (textRendererRequests.ContainsKey(target) == false)
            {
                //textRendererRequests.Add(target, Task<TextReader>.Run(() =>
                //{
                    TextRenderer result = null;
                    MakeTextRendererSemaphore.Wait();
                  
                        result = _textRenderers.Alloc((int)Mathf.ceil(w), (int)Mathf.ceil(h));//_makeTextRenderer(w, h);
                        if (result != null)
                        {
                            target.SetTextRenderer(result);
                        }
                   
                    MakeTextRendererSemaphore.Release();



                //}));
            }
            return null;
        }
        //private TextRenderer _makeTextRenderer(float w, float h)
        //{
        //    bool tenti = false;
        //    if (h>w) 
        //    {
        //        float a = w;
        //        w = h;
        //        h = a;
        //        tenti = true;
        //    }


        //    List<TextRenderer> textRenderers = new List<TextRenderer>();
        //    foreach (var a in _textRenderers) 
        //    {
        //        TextRenderer b;
        //        if (a.TryGetTarget(out b) && a != null)
        //        {
        //            textRenderers.Add(b);
        //        }
        //    }
        //    if (textRenderers.Count < _textRenderers.Count)
        //    {
        //        Debug.WriteLine(textRenderers.Count + " :countaHETTAZE: " + _textRenderers.Count);
        //    }

        //    //Debug.WriteLine("make TextRendere" + w + " :: " + h +" rends = "+ textRenderers.Count);
        //    //右下から順に確保していく。
        //    w = Mathf.ceil(w);
        //    h = Mathf.ceil(h);

        //    var hanteis = new List<Task>();

        //    List<Shapes.Rectangle> rects = new List<Shapes.Rectangle>();
        //    SemaphoreSlim semapho = new SemaphoreSlim(1, 1);
        //    void addrect(FXY np)
        //    {
        //        float maxx = 0, maxy = 0;
        //        foreach (var b in textRenderers)
        //        {
        //            if (onHani(b.rendZoneTenti, np.x, np.y - 1f
        //                , np.x - _TextRender.BitmapRender.Size.Width, np.y))
        //            {
        //                maxx = Mathf.max(b.rendZoneTenti.gettxy(b.rendZoneTenti.w, 0).x, maxx);
        //                if (maxx < w) 
        //                {
        //                    return;
        //                }
        //            }
        //        }
        //        foreach (var b in textRenderers)
        //        {
        //            if (onHani(b.rendZoneTenti, np.x - 1f, np.y
        //                , np.x, np.y - _TextRender.BitmapRender.Size.Height))
        //            {
        //                maxy = Mathf.max(b.rendZoneTenti.gettxy(0, b.rendZoneTenti.h).y, maxy); 
        //                if (maxy < h)
        //                {
        //                    return;
        //                }
        //            }
        //        }
        //        if ((np.x - maxx) > w && (np.y - maxy) > h)
        //        {
        //            var rect = new Shapes.Rectangle(maxx, maxy, np.x - maxx, np.y - maxy);
        //            semapho.Wait();
        //            rects.Add(rect);
        //            semapho.Release();

        //        }
        //    }

        //    addrect(new FXY(_TextRender.BitmapRender.Bitmap.Size.Width - 1, _TextRender.BitmapRender.Bitmap.Size.Height - 1));

        //    int preT = 0;
        //    int Range = Math.Max(textRenderers.Count / 10, 1);
        //    for (int t = Range; t < textRenderers.Count + Range; t += Range)
        //    {
        //        int tt = Math.Min(t, textRenderers.Count);
        //        int preTT = preT;

        //        //hanteis.Add(Task.Run(() =>
        //        {
        //            for (int ttt = preTT; ttt < tt; ++ttt)
        //            {
        //                var a = textRenderers[ttt];
        //                FXY left = null, up = null;
        //                //上に追加
        //                {
        //                    var np = a.rendZoneTenti.gettxy(a.rendZoneTenti.w, 0) - new FXY(0, 1);
        //                    if (np.x > 0 && np.y > 0)
        //                    {
        //                        bool ok = true;
        //                        for (int i = 0; i < textRenderers.Count; i++)
        //                        {
        //                            var b = textRenderers[i];
        //                            if (onHani(b.rendZoneTenti, np.x, np.y))
        //                            {
        //                                ok = false;
        //                                break;
        //                            }
        //                        }
        //                        if (ok)
        //                        {
        //                            addrect(np);
        //                        }
        //                    }
        //                }
        //                //左に追加
        //                {
        //                    var np = a.rendZoneTenti.gettxy(0, a.rendZoneTenti.h) - new FXY(1, 0);
        //                    if (np.x > 0 && np.y > 0)
        //                    {
        //                        bool ok = true;

        //                        for (int i = 0; i < textRenderers.Count; i++)
        //                        {
        //                            var b = textRenderers[i];
        //                            if (onHani(b.rendZoneTenti, np.x, np.y))
        //                            {
        //                                ok = false;
        //                                break;
        //                            }
        //                        }
        //                        if (ok)
        //                        {
        //                            addrect(np);
        //                        }
        //                    }
        //                }
        //            }
        //        }
        //      //    ));
        //        preT = t;
        //    }
        //    foreach (var a in hanteis)
        //    {
        //        a.Wait();
        //    }
        //    hanteis.Clear();

        //    Shapes.Rectangle res = null;
        //    //右下度で制限。
        //    float rightleft = 0;
        //    foreach (var a in rects)
        //    {
        //        if (a != null)
        //        {
        //            if (a.w > w && a.h > h)
        //            {
        //                rightleft = Mathf.max(a.x + a.y + a.w + a.h, rightleft);
        //            }
        //        }
        //    }
        //    foreach (var a in rects)
        //    {
        //        if (a != null)
        //        {
        //            //なるべく面積の大きいやつを選ぶ
        //            if (res == null || (res.menseki < a.menseki && (a.x + a.y + a.w + a.h) > rightleft * 0.75f))
        //            {
        //                if (a.w > w && a.h > h)
        //                {
        //                    res = a;
        //                }
        //            }
        //        }
        //    }
        //    rects.Clear();
        //    //何もなかったら無理やり左上の点を取る。
        //    if (res == null)
        //    {
        //        res = new Shapes.Rectangle(0, 0, w, h);
        //    }
        //    {
        //        var fxy = res.gettxy(res.w, res.h);
        //        res = new Shapes.Rectangle(Mathf.max(fxy.x - w, 0), Mathf.max(fxy.y - h, 0)
        //            , w, h);
        //    }

        //    var returns = new TextRenderer(this, _TextRender, _TextRenderBack, res,tenti);
        //    //右下順に並べる
        //    var ss = new supersort<TextRenderer>();
        //    ss.add(returns, returns.rendZoneTenti.x + returns.rendZoneTenti.y);
        //    foreach (var a in textRenderers)
        //    {
        //        ss.add(a, a.rendZoneTenti.x + a.rendZoneTenti.y);
        //    }
        //    ss.sort(false);
            
        //    _textRenderers.Clear();
        //    foreach (var a in ss.getresult()) 
        //    {
        //        _textRenderers.Add(new WeakReference<TextRenderer>(a));
        //    }


        //    foreach (var a in ss.getresult())
        //    {
        //        if (a != returns)
        //        {
        //            var dR = (Rectangle)returns.rendZoneTenti.clone();
        //            var aR = (Rectangle)a.rendZoneTenti.clone();

        //            if (onHani(dR, aR))
        //            {
        //                a.Changed();

        //            }
        //        }
        //    }

        //    // Debug.WriteLine("returns "+returns.rendZone.ToSave().getData());

        //    return returns;
        //}
 
        internal void Drawed(TextRenderer D)
        {
            /*
            List<TextRenderer> textRenderers = new List<TextRenderer>();
            foreach (var a in new List<WeakReference<TextRenderer>>(_textRenderers))
            {
                TextRenderer b;
                if (a.TryGetTarget(out b))
                {
                    textRenderers.Add(b);
                }
            }
            foreach (var a in textRenderers)
            {
                if (a != D)
                {
                    var dR = (Rectangle)D.rendZoneTenti.clone();
                    var aR = (Rectangle)a.rendZoneTenti.clone();
                    
                    if (onHani(dR,aR))
                    {
                        a.Changed();
                        
                    }
                }
            }*/
        }

        /// <summary>
        /// ビットマップに色を付けて返す。少しでも色付けちゃうと重くなる悪いシステム
        /// </summary>
        /// <param name=""></param>
        /// <param name="color">opacityは関係ない</param>
        /// <returns></returns>
        public ID2D1Bitmap Blend(ID2D1Bitmap bitmap, ColorC color)
        {
            if (color.r == 1 && color.g == 1 && color.b == 1) { return bitmap; }
            var d2dContext = _BlendRender.DeviceContext;


            //_BlendRender.PushAxisAlignedClip(new Rectangle(0,0,bitmap.PixelSize.Width, bitmap.PixelSize.Height)
            //    , AntialiasMode.PerPrimitive);


            var blend = new Vortice.Direct2D1.Effects.ColorMatrix(d2dContext);
            blend.SetInput(0, bitmap, new SharpGen.Runtime.RawBool(true));

            var trans=new Vortice.Direct2D1.Effects.AffineTransform2D(d2dContext);
            trans.SetInputEffect(0,blend, new SharpGen.Runtime.RawBool(true));

            var colormatrix = new Matrix5x4(
            color.r,0,0,0,
            0,color.g,0,0,
            0,0,color.b,0,
            0,0,0,1,
            0,0,0,0
            );

            blend.Matrix = colormatrix;


            //_BlendRender.BeginDraw();
            d2dContext.BeginDraw();


            d2dContext.Clear(new ColorC(0, 0, 0, 0));
            //_BlendRender.Clear(new ColorC(0, 0, 0, 0));


            d2dContext.DrawImage(blend);

            d2dContext.EndDraw();
            //_BlendRender.BeginDraw();

            d2dContext.Dispose();

            blend.Release();
            //blend.Dispose();
            //_BlendRender.PopAxisAlignedClip();

            return _BlendRender.BitmapRender.Bitmap;

        }
    }
    class TextRendererMemoryRow
    {
        public int x, y, w, h;
        Display parent;
        C3BitmapRenderSet render;
        C3BitmapRenderSet renderBack;

        //絶対消えない奴を列の先頭に置く。
        TextRenderer StartFlag;
        List<WeakReference<TextRenderer>> _textRenderers = new List<WeakReference<TextRenderer>>();
        List<TextRenderer> textRenderers = new List<TextRenderer>();
        List<int> MemoryPointSize = new List<int>();
        /// <summary>
        /// 対応するtextRenderesのインデックスが詰まっている。 -1で先頭って感じ
        /// </summary>
        List<WeakReference<TextRenderer>>[] MemoryPoint;
        public TextRendererMemoryRow(int x, int y, int w, int h, Display parent, C3BitmapRenderSet render, C3BitmapRenderSet renderBack)
        {
            this.x = x;
            this.y = y;
            this.w = w;
            this.h = h;

         

            this.parent = parent;
            this.render = render;
            this.renderBack = renderBack;

            StartFlag = new TextRenderer(parent, render, renderBack, new Rectangle(x, y, 0, 0), false);
            StartFlag.RightMemory = w;
            _textRenderers.Add(new WeakReference<TextRenderer>(StartFlag));

            MemoryPoint = new List<WeakReference<TextRenderer>>[TextRendererMemory.CalcMemory(w, false)+1];
            for (int i = 0; i < MemoryPoint.Length; ++i)
            {
                MemoryPoint[i] = new List<WeakReference<TextRenderer>>();
            }
            var a = TextRendererMemory.CalcMemory(StartFlag.RightMemory, false);
            MemoryPoint[a].Add(new WeakReference<TextRenderer>(StartFlag));
        }
        int GoodMemory(int RequestW, out int LeftIdx)
        {
            for (int i = TextRendererMemory.CalcMemory(RequestW,true); i < MemoryPoint.Length; ++i) 
            {
                if (MemoryPoint[i].Count > 0)
                {
                    for (int t = 0; t < MemoryPoint[i].Count; ++t) 
                    {
                        if (MemoryPoint[i][t].TryGetTarget(out var res)) 
                        {
                            var idx=textRenderers.IndexOf(res);
                            LeftIdx = idx;
                                   
                            return idx + 1;
                        }
                    }
                  
                }
            }
            /*
            for (int i = 0; i < textRenderers.Count - 1; ++i)
            {
                float memoryW = textRenderers[i + 1].rendZoneTenti.x - (textRenderers[i].rendZoneTenti.x + textRenderers[i].rendZoneTenti.w);
                if (RequestW < memoryW)
                {
                    outX = textRenderers[i].rendZoneTenti.x + textRenderers[i].rendZoneTenti.w;
                    return i + 1;
                }
            }
            if (textRenderers.Count > 0)
            {
                float memoryW = w - (textRenderers[textRenderers.Count - 1].rendZoneTenti.x + textRenderers[textRenderers.Count - 1].rendZoneTenti.w);
                if (RequestW < memoryW)
                {
                    outX = textRenderers[textRenderers.Count - 1].rendZoneTenti.x + textRenderers[textRenderers.Count - 1].rendZoneTenti.w;
                    return textRenderers.Count;
                }
            }
            else
            {
                if (RequestW < w)
                {
                    outX = 0;
                    return 0;
                }
            }
            */

            LeftIdx = -1;
            return -1;
        }
        public TextRenderer Alloc(int RequestW, int RequestH, bool Tenti)
        {
            textRenderers.Clear();
            {
                int deleteStart = -1;
                for (int i = 0; i < _textRenderers.Count; ++i)
                {
                    TextRenderer b;
                    if (_textRenderers[i].TryGetTarget(out b))
                    {
                        if (deleteStart != -1)
                        {
                            var leftBox = textRenderers[textRenderers.Count-1];
                            var leftMemoryPoint = TextRendererMemory.CalcMemory(leftBox.RightMemory, false);
                            for (int iii = MemoryPoint[leftMemoryPoint].Count - 1; iii >= 0; --iii)
                            {
                                if (MemoryPoint[leftMemoryPoint][iii].TryGetTarget(out var memory))
                                {
                                    if (memory == leftBox)
                                    {
                                        MemoryPoint[leftMemoryPoint].RemoveAt(iii);
                                    }
                                }
                                else
                                {
                                    MemoryPoint[leftMemoryPoint].RemoveAt(iii);
                                }
                            }
                            leftBox.RightMemory = (b.rendZoneTenti.x - (leftBox.rendZoneTenti.x + leftBox.rendZone.w));
                            MemoryPoint[TextRendererMemory.CalcMemory(leftBox.RightMemory, false)].Add(new WeakReference<TextRenderer>(leftBox));
                            deleteStart = -1;
                        }
                        textRenderers.Add(b);
                    }
                    else
                    {
                        if (deleteStart == -1)
                        {
                            deleteStart = i;
                        }
                    }
                }

                if (deleteStart != -1)
                {
                    var leftBox = textRenderers[textRenderers.Count - 1];
                    var leftMemoryPoint = TextRendererMemory.CalcMemory(leftBox.RightMemory, false);
                    for (int iii = MemoryPoint[leftMemoryPoint].Count - 1; iii >= 0; --iii)
                    {
                        if (MemoryPoint[leftMemoryPoint][iii].TryGetTarget(out var memory))
                        {
                            if (memory == leftBox)
                            {
                                MemoryPoint[leftMemoryPoint].RemoveAt(iii);
                            }
                        }
                        else
                        {
                            MemoryPoint[leftMemoryPoint].RemoveAt(iii);
                        }
                    }
                    leftBox.RightMemory = (w - (leftBox.rendZoneTenti.x + leftBox.rendZone.w));
                    MemoryPoint[TextRendererMemory.CalcMemory(leftBox.RightMemory, false)].Add(new WeakReference<TextRenderer>(leftBox));
                    deleteStart = -1;
                }
            }
            int idx = GoodMemory(RequestW + 1, out var leftIdx);
            if (idx < 0)
            {
                return null;
            }

            TextRenderer leftRender = null;
                leftRender = textRenderers[leftIdx];
            int outX = (int)Math.Ceiling(leftRender.rendZoneTenti.x + leftRender.rendZoneTenti.w);
           

            Rectangle res = new Rectangle(x + outX + 1, y, RequestW, RequestH, 0);


            var returns = new TextRenderer(parent, render, renderBack, res, Tenti);
            {
                var leftMemoryPoint = TextRendererMemory.CalcMemory(leftRender.RightMemory, false);
                for (int i = MemoryPoint[leftMemoryPoint].Count - 1; i >= 0; --i)
                {
                    if (MemoryPoint[leftMemoryPoint][i].TryGetTarget(out var memory))
                    {
                        if (memory == leftRender)
                        {
                            MemoryPoint[leftMemoryPoint].RemoveAt(i);
                        }
                    }
                    else
                    {
                        MemoryPoint[leftMemoryPoint].RemoveAt(i);
                    }
                }
            }

            if (0 < idx)
            {
                returns.RightMemory = leftRender.RightMemory - (returns.rendZoneTenti.w + returns.rendZoneTenti.x - (leftRender.rendZoneTenti.x + leftRender.rendZoneTenti.w));
                MemoryPoint[TextRendererMemory.CalcMemory(returns.RightMemory,false)].Add(new WeakReference<TextRenderer>(returns));

                leftRender.RightMemory = returns.rendZoneTenti.x - (leftRender.rendZoneTenti.x + leftRender.rendZoneTenti.w);
                MemoryPoint[TextRendererMemory.CalcMemory(leftRender.RightMemory, false)].Add(new WeakReference<TextRenderer>(leftRender));
            }
            
            _textRenderers.Clear();

            foreach (var a in textRenderers)
            {
                _textRenderers.Add(new WeakReference<TextRenderer>(a));
            }

            _textRenderers.Insert(idx, new WeakReference<TextRenderer>(returns));

            //Debug.WriteLine(textRenderers.Count + " KAKUHO222 " + _textRenderers.Count);
            textRenderers.Clear();
            return returns;
        }
    }
    class TextRendererMemory 
    {
        public const float MemoryDivide = 64;
        public static int CalcMemory(int size,bool need)
        {
            if (need == true)
            {
                return (int)Math.Ceiling(size / MemoryDivide);
            }
            return (int)Math.Floor(size / MemoryDivide);
        }
        public static int CalcMemory(float size,bool need)
        {
            if (need == true)
            {
                return (int)Math.Ceiling(size / MemoryDivide);
            }
            return (int)Math.Floor(size / MemoryDivide);
        }
        int w, h;
        List<TextRendererMemoryRow>Memory;

        Display parent;
        C3BitmapRenderSet render;
        C3BitmapRenderSet renderBack;

        public int Count { get { return Memory.Count; } }

        public TextRendererMemory(int w, int h, Display parent, C3BitmapRenderSet render, C3BitmapRenderSet renderBack)
        {
            Memory = new List<TextRendererMemoryRow>();
            this.w = w;
            this.h = h;

            this.parent = parent;
            this.render = render;
            this.renderBack = renderBack;
        }
        public TextRenderer Alloc(int RequestW, int RequestH)
        {
            bool Tenti = RequestW < RequestH;
            if (Tenti) 
            {
                var a = RequestW;
                RequestW = RequestH;
                RequestH = a;
            }


            foreach (var a in Memory) 
            {
                if (((a.h - MemoryDivide) <= RequestH) && RequestH <= a.h)
                {
                    var ptr = a.Alloc(RequestW, RequestH, Tenti);
                    if (ptr != null)
                    {
                        return ptr;
                    }
                }

            }

            if (Memory.Count == 0)
            {
                int Takasa = (int)(Mathf.ceil(RequestH / MemoryDivide)*MemoryDivide);
                if (Takasa <= h)
                {
                    var newRow = new TextRendererMemoryRow(0, 0, w,Takasa, parent, render, renderBack);
                    Memory.Add(newRow);

                    var ptr = newRow.Alloc(RequestW, RequestH, Tenti);
                    if (ptr != null)
                    {
                        return ptr;
                    }
                }
            }
            else 
            {
                int Takasa = (int)(Mathf.ceil(RequestH / MemoryDivide) * MemoryDivide);
                var last = Memory.Last();
                if (Takasa <= (h - (last.y + last.h)))
                {
                    var newRow = new TextRendererMemoryRow(0, last.y+last.h+1, w, Takasa, parent, render, renderBack);
                    Memory.Add(newRow);

                    var ptr = newRow.Alloc(RequestW, RequestH, Tenti);
                    if (ptr != null)
                    {
                        return ptr;
                    }
                }
               
            }

            return null;
        }
    }
}



