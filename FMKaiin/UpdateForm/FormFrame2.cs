using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using ComponentForm;
using ComponentRegistry;
using ComponentIO;
using ComponentDB;
using ComponentSUI;

namespace App
{
	/// <summary>
	/// S 系のコントロール（comset の UI）で作った画面のスーパークラス。
	/// </summary>
	/// <remarks>
	/// [作成者 K.Tada] の FormFrame をもとに作った。
	/// </remarks>
	//¶ 2026/12/31 CC 日付の欄（SDateBox）が、読めない日付を元の値へ戻したときの知らせを受ける（ISDateInputRevertedReceiver。QA-003）
	public partial class FormFrame2 : Form, ISDateInputRevertedReceiver
	{
		#region *** API ***
		/// <summary>
		/// MaxWindowTrackSize以上のサイズにするためのAPI関数。
		/// http://dobon.net/vb/dotnet/form/minimumsize.html
		/// を参考。
		/// </summary>
		/// <param name="hWnd"></param>
		/// <param name="X"></param>
		/// <param name="Y"></param>
		/// <param name="nWidth"></param>
		/// <param name="nHeight"></param>
		/// <param name="bRepaint"></param>
		/// <returns></returns>
		[System.Runtime.InteropServices.DllImport("user32.dll")]
		private static extern bool MoveWindow(
										IntPtr hWnd,
										int X,
										int Y,
										int nWidth,
										int nHeight,
										bool bRepaint);

		//¶ 2026/12/29 CC 作業領域に合わせて縮めるまでの間、画面より大きいウィンドウを Windows に縮めさせないために使う（QA-054）
		/// <summary>ウィンドウの大きさの上限と下限を尋ねるメッセージ</summary>
		const int WM_GETMINMAXINFO = 0x0024;

		[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
		struct POINT
		{
			public int x;
			public int y;
		}

		/// <summary>WM_GETMINMAXINFO で受け渡す、ウィンドウの大きさの上限と下限</summary>
		[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
		struct MINMAXINFO
		{
			public POINT ptReserved;
			public POINT ptMaxSize;
			public POINT ptMaxPosition;
			public POINT ptMinTrackSize;
			public POINT ptMaxTrackSize;
		}
		#endregion

		#region *** Protected Value ***
		/// <summary>
		/// フォームレイアウト
		/// </summary>
		protected FormLayout layout;
		/// <summary>
		/// ツールチップ
		/// </summary>
		protected AppToolTip appToolTip = null;
		/// <summary>
		/// ファンクションキー（FunctionKeyBar に、キーごとの処理を結び付けるもの）。
		/// このクラスでは参照していないので、ファンクション キーのバーが無い画面では null のままでよい。
		/// </summary>
		protected FunctionKeyBinder funcKeys = null;
		/// <summary>
		/// フォームが閉じられた時の理由
		/// </summary>
		protected FormCloseReason formCloseReason = FormCloseReason.None;

		/// <summary>
		/// 初期表示位置を継承クラス側で固定するか
		/// ※継承先のコンストラクタで指定すること
		/// </summary>
		protected bool startPositionFixed = false;

		//¶ 2026/12/29 CC 画面が作業領域に収まらないときに、縮めてスクロールさせるか（QA-054）
		/// <summary>
		/// 画面が作業領域（画面からタスク バーを除いた範囲）に収まらないときに、収まる大きさまで縮めて、スクロール バーで見られるようにするか
		/// ※画面の大きさを自分で決める継承クラス（最大化して開く画面など）は、コンストラクタで false にすること
		/// </summary>
		protected bool fitsToWorkingArea = true;
		#endregion

		#region *** Private Value（作業領域に合わせる処理） ***
		/// <summary>
		/// 作業領域に合わせる処理（fitToWorkingArea）を済ませたか。済むまでは、ウィンドウの大きさの上限を外しておく（WndProc）
		/// </summary>
		bool fittedToWorkingArea = false;
		#endregion

		#region *** Private Value ***
		/// <summary>
		/// ダイアログフォームとして表示するかを取得・設定します。ダイアログフォームでない場合は、FormBorderStyle = Noneが指定されます。
		/// </summary>
		bool isDialogForm = true;
		/// <summary>
		/// このフォームが解放するDBView
		/// </summary>
		List<DBView> ownedViews = new List<DBView>();
		/// <summary>
		/// 画面の DPI に合わせた拡大（scaleForDeviceDpi）を実行済みか
		/// </summary>
		bool scaledForDeviceDpi = false;
		//¶ 2026/12/31 CC 追加（QA-003）
		/// <summary>
		/// 日付の欄が、読めない日付を元の値へ戻したときの知らせ（OnDateInputReverted）に使うツールチップ。
		/// 画面の知らせ（appToolTip）とは別に持つ。appToolTip は、次の知らせを出すときに前の知らせを消すので、同じものを使うと、
		/// 日付の知らせと、同じ操作で出た画面の知らせ（空欄・重複など）の、先に出たほうが消える。
		/// 同じ欄を指す知らせは、後から出したほうだけが残る（SToolTip の決まり）。
		/// </summary>
		AppToolTip appDateToolTip = null;
		#endregion

		#region *** Property ***
		/// <summary>
		/// ダイアログフォームとして表示するかを取得・設定します。ダイアログフォームでない場合は、FormBorderStyle = Noneが指定されます。
		/// </summary>
		[Description("ダイアログフォームとして表示するかを取得・設定します。ダイアログフォームでない場合は、FormBorderStyle = Noneが指定されます。")]
		public bool IsDialogForm
		{
			get { return isDialogForm; }
			set 
			{ 
				isDialogForm = value; 
				setFormStyle();
			}

		}

		/// <summary>
		/// 描画時のチラツキを抑える為のマスク処理をするか取得・設定します。
		/// </summary>
		public bool ShownMask
		{
			get { return isMask; }
			set { isMask = value; }
		}
		bool isMask = true;

		/// <summary>
		/// フォームが閉じられた理由を取得します。
		/// </summary>
		public FormCloseReason FormCloseReason
		{
			get { return formCloseReason; }
		}

		/// <summary>
		/// エンターキーによるフォーカス遷移
		/// </summary>
		public bool EnterFocus { get; set; }
		#endregion

		#region *** Constructor ***
		/// <summary>
		/// コンストラクタ
		/// </summary>
		public FormFrame2()
		{
			initialize();
		}

		void initialize()
		{
			InitializeComponent();

			EnterFocus = true;

			this.Shown += new EventHandler(FormFrame_Shown);
			this.Load += new EventHandler(FormFrame_Load);
			this.Disposed += new EventHandler(FormFrame_Disposed);
			this.FormClosing += new FormClosingEventHandler(FormFrame_FormClosing);
		}
		#endregion

		#region *** Protected Event ***
		/// <summary>
		/// 解放処理
		/// </summary>
		protected virtual void FormFrame_Disposed(object sender, EventArgs e)
		{
			foreach (DBView dv in ownedViews)
			{
				dv.Dispose();
			}
			ownedViews.Clear();

			this.BindingContext = null;
		}
		//¶ 2026/11/25 ClaudeCode ここから 高 DPI の環境で、文字だけが大きくなって見切れる問題への対応
		/// <summary>
		/// ロード処理の入口。画面の位置決め（親の中央へ寄せる処理）より前に、DPI に合わせた拡大を済ませます。
		/// </summary>
		protected override void OnLoad(EventArgs e)
		{
			scaleForDeviceDpi();

			base.OnLoad(e);

			//¶ 2026/12/29 CC Load の処理（継承クラスが大きさを変えることがある）と、親の中央へ寄せる処理が済んでから、大きさを確かめる
			fitToWorkingArea();
		}

		/// <summary>
		/// 画面の DPI に合わせて、フォームとコントロールを 1 回だけ拡大します。DPI が 96（等倍）の環境では何もしません。
		/// </summary>
		/// <remarks>
		/// 派生フォームの Designer は 96 DPI 基準の座標で書かれていて、文字の大きさに合わせた自動拡大（AutoScaleMode = Font）を指定している。
		/// しかし、その自動拡大を InitializeComponent の中で働かせると、Label の大きさだけが 2 回拡大されてしまう。
		/// このクラスがフォントを先に設定しているので、Label はフォームへ追加された時点でフォントが変わり、
		/// 自分の大きさを設定し直す。その設定し直した大きさが、もう一度拡大の対象になるため。
		/// そこで、InitializeComponent の間は AutoScaleMode = None にして自動拡大を止めておき（FormFrame2.Designer.cs）、
		/// すべてのコントロールが追加され終わったここで、基準を設定し直して 1 回だけ拡大する。
		/// FormFrame2.Designer.cs の AutoScaleMode = None を消すと、上記の 2 回拡大が起きるので消さないこと。
		/// 最大化して開く画面と、画面の大きさに合わせてコントロールを動かす画面（FormLayout）は、その設定を、この拡大の後
		/// （OnLoad で base を呼んだ後）に行うこと。先に行うと、広げたコントロールがさらに拡大されて、画面からはみ出す（例: FormReportPreview2）。
		/// </remarks>
		void scaleForDeviceDpi()
		{
			if (DesignMode == true || scaledForDeviceDpi == true)
			{
				return;
			}
			scaledForDeviceDpi = true;

			// 派生フォームが自動拡大を指定していない場合は対象外
			if (this.AutoScaleMode != AutoScaleMode.Font)
			{
				return;
			}

			// 文字が実際に描かれる DPI を取得する。
			//¶ 2026/12/14 CC アプリのマニフェスト（app.manifest）で高 DPI 対応を宣言したので、ここで実際の DPI が得られる。
			// 宣言を外すと、実際の DPI にかかわらず 96 になり、この拡大は働かない（Windows が画面を引き伸ばすので、ぼやける）
			float scale;
			using (Graphics g = this.CreateGraphics())
			{
				scale = g.DpiX / 96f;
			}
			if (scale == 1f)
			{
				return;
			}

			// Windows フォームは「いまの文字の大きさ ÷ 基準の大きさ」を拡大率にする。
			// 基準（AutoScaleDimensions）を 96 DPI のときの文字の大きさに設定し直すと、拡大率が DPI の比率になる。
			// （Designer が指定した基準は、AutoScaleMode が None から Font に変わる時点で捨てられている）
			// レイアウトを止めておかないと、基準を設定した時点で「何も拡大しない自動拡大」が走り、基準が元に戻ってしまう。
			SizeF current = this.CurrentAutoScaleDimensions;
			this.SuspendLayout();
			try
			{
				this.AutoScaleDimensions = new SizeF(current.Width / scale, current.Height / scale);
				this.PerformAutoScale();
			}
			finally
			{
				this.ResumeLayout(false);
				this.PerformLayout();
			}
		}
		//¶ 2026/11/25 ClaudeCode ここまで

		//¶ 2026/12/29 CC ここから 倍率を上げた PC や小さい画面で、画面の下や右が作業領域からはみ出す問題への対応（QA-054）
		/// <summary>
		/// 画面が作業領域に収まらないときに、収まる大きさまで縮め、はみ出した部分をスクロール バーで見られるようにします。
		/// 収まるときは何もしません。
		/// </summary>
		/// <remarks>
		/// 字や欄の大きさ（DPI に合わせた拡大の率）は変えず、画面の枠だけを縮める。ファンクション キーの帯も画面の一部として一緒にスクロールする。
		/// 縮める前の中の大きさ（下・右の辺に付けた部品の分は除く）を AutoScrollMinSize に入れておくので、Anchor や Dock で置いたコントロールは、縮めた枠に合わせて動かず、
		/// 元の位置のままスクロールする（AutoScrollMinSize を入れないと、下や右に寄せたコントロールが上や左へ詰まって重なる）。
		/// フォーカスが移ると、Windows フォームがそのコントロールが見える所までスクロールする。
		/// </remarks>
		void fitToWorkingArea()
		{
			if (fittedToWorkingArea == true)
			{
				return;
			}
			fittedToWorkingArea = true;

			if (DesignMode == true || fitsToWorkingArea == false || isDialogForm == false || this.WindowState != FormWindowState.Normal)
			{
				return;
			}

			Rectangle area = getTargetScreen().WorkingArea;
			Size outer = this.Size;
			bool tooHigh = outer.Height > area.Height;
			bool tooWide = outer.Width  > area.Width;
			if (tooHigh == false && tooWide == false)
			{
				return;
			}

			// 中のコントロールの配置は、縮める前の大きさのままにする
			//¶ 2026/12/30 CC 下・右の辺に付けた部品（ファンクション キーの帯）の大きさは除く（QA-173。理由は getDockedBottomRightSize）
			Size docked = getDockedBottomRightSize();
			this.AutoScrollMinSize = new Size(Math.Max(0, this.ClientSize.Width - docked.Width), Math.Max(0, this.ClientSize.Height - docked.Height));
			this.AutoScroll = true;

			// 縦だけはみ出すときは、縦のスクロール バーの分だけ幅を広げる（広げないと中の幅が足りなくなり、横のスクロール バーまで出る）。横も同じ
			int width  = tooWide ? area.Width  : outer.Width  + (tooHigh ? SystemInformation.VerticalScrollBarWidth   : 0);
			int height = tooHigh ? area.Height : outer.Height + (tooWide ? SystemInformation.HorizontalScrollBarHeight : 0);
			width  = Math.Min(width,  area.Width);
			height = Math.Min(height, area.Height);
			this.Size = new Size(width, height);

			// 縮めた大きさで、親（無ければ作業領域）の中央へ置き直し、作業領域の外へ出ないようにする
			Rectangle center = (this.Owner != null) ? this.Owner.Bounds : area;
			int x = center.Left + (center.Width  - width)  / 2;
			int y = center.Top  + (center.Height - height) / 2;
			x = Math.Max(area.Left, Math.Min(x, area.Right  - width));
			y = Math.Max(area.Top,  Math.Min(y, area.Bottom - height));
			this.StartPosition = FormStartPosition.Manual;
			this.Location = new Point(x, y);
		}

		//¶ 2026/12/30 CC 追加（QA-173）
		/// <summary>
		/// 画面の下の辺に付けた（Dock が Bottom）見えている部品の高さの合計と、右の辺に付けた（Dock が Right）部品の幅の合計を返します。
		/// </summary>
		/// <remarks>
		/// スクロールする画面（AutoScroll）は、中身の広さを、AutoScrollMinSize に、下・右の辺に付けた部品の大きさを足して決める
		/// （上・左の辺に付けた部品と、Fill の部品は足さない）。
		/// ファンクション キーの帯（FunctionKeyBar）は、既定で下の辺に付くので、足された分だけ中身が縦に伸び、帯が縮める前の位置より下へずれる。
		/// そのため、fitToWorkingArea は、AutoScrollMinSize を、この大きさを除いて渡す。
		/// </remarks>
		Size getDockedBottomRightSize()
		{
			int width  = 0;
			int height = 0;

			foreach (Control control in this.Controls)
			{
				if (control.Visible == false)
				{
					continue;
				}

				if (control.Dock == DockStyle.Bottom)
				{
					height += control.Height;
				}
				else if (control.Dock == DockStyle.Right)
				{
					width += control.Width;
				}
			}

			return new Size(width, height);
		}

		/// <summary>
		/// 画面を出す先のディスプレイを返します。親があれば親のディスプレイ、無ければマウスのあるディスプレイ。
		/// </summary>
		Screen getTargetScreen()
		{
			if (this.Owner != null)
			{
				return Screen.FromControl(this.Owner);
			}
			return Screen.FromPoint(Cursor.Position);
		}

		/// <summary>
		/// 作業領域に合わせる処理が済むまでは、ウィンドウの大きさの上限（既定では画面の大きさほど）を外します。
		/// </summary>
		/// <remarks>
		/// 上限を外さないと、DPI に合わせて拡大した時点で、画面より大きいウィンドウを Windows が縮めてしまう。
		/// 縮めたのはウィンドウだけで、中のコントロールは拡大した位置のままなので、下や右のコントロールがウィンドウの外に出て、
		/// 縮める前の大きさ（スクロールで見せる範囲）も分からなくなる。
		/// 継承クラスが MaximumSize を指定しているときは、その指定に従う（上限を外さない）。
		/// </remarks>
		protected override void WndProc(ref Message m)
		{
			base.WndProc(ref m);

			if (m.Msg == WM_GETMINMAXINFO && liftsSizeLimit() == true)
			{
				MINMAXINFO info = (MINMAXINFO)System.Runtime.InteropServices.Marshal.PtrToStructure(m.LParam, typeof(MINMAXINFO));
				// Windows の座標の上限（約 32767）より小さい、十分に大きい値
				info.ptMaxTrackSize.x = 30000;
				info.ptMaxTrackSize.y = 30000;
				System.Runtime.InteropServices.Marshal.StructureToPtr(info, m.LParam, false);
			}
		}

		/// <summary>
		/// 作業領域に合わせる処理が済むまでは、画面より大きい大きさの指定も、そのとおりにします。
		/// </summary>
		/// <remarks>
		/// Form.SetBoundsCore は、指定の大きさを画面の大きさほど（SystemInformation.MaxWindowTrackSize）で切り詰める。
		/// DPI に合わせた拡大でそれが起きると、中のコントロールだけが拡大した位置に残り、ウィンドウの外へ出る。
		/// そこで、切り詰められたときは、SetBoundsUnlimited と同じく MoveWindow で指定の大きさにし直す（上限は WndProc で外してある）。
		/// </remarks>
		protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
		{
			base.SetBoundsCore(x, y, width, height, specified);

			if (liftsSizeLimit() == true && this.IsHandleCreated == true && (width > this.Width || height > this.Height))
			{
				MoveWindow(this.Handle, this.Left, this.Top, Math.Max(width, this.Width), Math.Max(height, this.Height), false);
				this.UpdateBounds();
			}
		}

		/// <summary>
		/// ウィンドウの大きさの上限を外すか。作業領域に合わせる処理の対象の画面で、その処理が済むまでの間だけ外す。
		/// 継承クラスが MaximumSize を指定しているときは、その指定に従う（外さない）。
		/// </summary>
		bool liftsSizeLimit()
		{
			return fittedToWorkingArea == false && fitsToWorkingArea == true && isDialogForm == true
				&& this.WindowState == FormWindowState.Normal && this.MaximumSize.IsEmpty == true && DesignMode == false;
		}
		//¶ 2026/12/29 CC ここまで

		//¶ 2026/11/26 ClaudeCode ここから タイトルバーの色を、メイン画面（FormMain2）と同じにする
		/// <summary>
		/// ウィンドウ ハンドルが作られたときに、タイトルバーの色を設定します。
		/// このクラスを継承する画面は、すべて同じ色になります。色を指定できない Windows（10 以前）では、標準の色のままです。
		/// </summary>
		protected override void OnHandleCreated(EventArgs e)
		{
			base.OnHandleCreated(e);

			TitleBarColor.ApplyStandard(this);
		}
		//¶ 2026/11/26 ClaudeCode ここまで

		/// <summary>
		/// ロード処理
		/// </summary>
		protected virtual void FormFrame_Load(object sender, EventArgs e)
		{
			// チラつき防止用マスク
			pnlMask.BringToFront();
			pnlMask.Visible = isMask;
			//■ フォームスタイルを設定
			setFormStyle();

			// ツールチップの初期化
			appToolTip = new AppToolTip(this);
			//¶ 2026/12/31 CC 日付の欄の知らせの分（QA-003）
			appDateToolTip = new AppToolTip(this);

			//■ 継承先の固定位置で表示
			if (startPositionFixed == true)
			{
				return;
			}

			if (isDialogForm == false)
			{
				// フォーム内フォーム以降の処理はしない
				return;
			}

			this.BackColor = AppConst.FormBackColor;

			// ファンクションの実行
			SetFunction();

			// 初期表示ポジション
			this.StartPosition = FormStartPosition.CenterParent;

			////■ フォーム位置をレジストリから復帰
			//RegControl.PopXYWH((Control)this);

			//// 幅・高さについては解像度以上のサイズ指定されているかもしれないので、 個別で対応する。
			//object w = RegControl.Pop(this, "_w");
			//if (w != null)
			//{
			//	SetWidthUnlimited(Cast.Int(w));
			//}
			//object h = RegControl.Pop(this, "_h");
			//if (h != null)
			//{
			//	SetHeightUnlimited(Cast.Int(h));
			//}

			//// ウィンドウ状態を反映
			//this.WindowState = AppRegistry.ReadFormStateEnum<FormWindowState>(this, AppConst.RegWindowState, FormWindowState.Normal);
		}
	
		/// <summary>
		/// フォームが閉じられる時の処理
		/// </summary>
		protected virtual void FormFrame_FormClosing(object sender, FormClosingEventArgs e)
		{

			//■ 解放しきれてないメモリを強制解放。
			//   (不必要なldbファイルの解放。）
			GC.Collect();

			if (isDialogForm == false)
			{
				// フォーム内フォームなら処理しない
				return;
			}
		}

		/// <summary>
		/// ファンクションの設定
		/// </summary>
		protected virtual void SetFunction()
		{
		}
		#endregion

		#region *** Event ***
		/// <summary>
		/// 初回描画処理
		/// </summary>
		protected virtual void FormFrame_Shown(object sender, EventArgs e)
		{
			// キーダウンイベントの登録
			this.KeyPreview = true;
			this.KeyDown	+= new KeyEventHandler(FormFrame_KeyDown);
			this.KeyPress	+= new KeyPressEventHandler(FormFrame_KeyPress);

			this.PerformAutoScale();

			// 最後にマスクを外す
			pnlMask.Visible = false;
		}

		/// <summary>
		/// キーダウン処理
		/// </summary>
		protected virtual void FormFrame_KeyDown(object sender, KeyEventArgs e)
		{
			Form frm = (Form)sender;
			
			//■ ファンクションキーの標準ショートカットの抑止
			e.Handled = Patcher_CheckShortcutForKillingWindowsAction(e.KeyCode, e.Alt);

			if (CheckEnabledFormKeyPreview(e.KeyCode) == true)
			{
				return;
			}

			if (frm.ActiveControl == null)
			{
				return;
			}

			if (EnterFocus == true)
			{
				FormCommon.EnterFocusKeyDown(sender, e);
			}
		}

		/// <summary>
		/// ファンクションキーによるWindows標準ショートカット機能を抑止するかチェックします。
		/// </summary>
		/// <param name="keycode">キーコード</param>
		/// <param name="alt">Altキー</param>
		/// <returns></returns>
		public bool Patcher_CheckShortcutForKillingWindowsAction(Keys keycode, bool alt)
		{
			bool	handled = false;

			if (isDialogForm == false) 
			{
				// フォーム内フォームは無視。
				return handled;
			}
			
			if ((keycode == Keys.F4 && alt == true) ||
				(keycode == Keys.F10))
			{
				// Alt+F4とF10キーは無効とする。
				handled  = true;
			}

			return handled;
		}
		
		/// <summary>
		/// フォームでキープレビューしても問題ないか調査します。
		/// </summary>
		/// <returns></returns>
		public bool CheckEnabledFormKeyPreview(Keys keycode)
		{
			bool	handled = false;

			//¶ 2026/11/25 ClaudeCode ここから S 系のコントロールへの対応
			// 「このキーは自分で使う」と答えたコントロールには、そのキーを任せる
			// （一覧やカレンダーを開いている間の Enter で、指している行・日を確定する、など）。
			// コントロールの種類ごとの判定をここへ足さなくて済むよう、インターフェースで尋ねている
			ComponentSUI.ISKeyUser keyUser = this.ActiveControl as ComponentSUI.ISKeyUser;
			if (keyUser != null && keyUser.UsesKey(keycode) == true)
			{
				return true;
			}
			//¶ 2026/11/25 ClaudeCode ここまで

			return handled;
		}

	
		/// <summary>
		/// キープレス処理
		/// </summary>
		protected virtual void FormFrame_KeyPress(object sender, KeyPressEventArgs e)
		{
			if (EnterFocus == true)
			{
				FormCommon.EnterFocusKeyPress(sender, e);
			}
		}

		//¶ 2026/12/31 CC 追加（QA-003）。前は、知らせなしに元の値へ戻り、そのまま登録や出力が進んでいた
		/// <summary>
		/// 画面の中の日付の欄（SDateBox）が、入力された字を日付として読めずに、入力する前の値へ戻したときに呼ばれます。
		/// その欄のすぐ下に、戻したことを知らせます。
		/// </summary>
		/// <remarks>
		/// 欄が自分の親をたどって知らせてくるので、画面ごと・欄ごとにイベントをつながなくても、タブの中の欄や、一覧のセルに重ねた欄の分も届く。
		/// ファンクション キーは、ここで知らせを受けると、その 1 回は処理を実行しない（FunctionKeyBinder.Exec）。もう一度押すと、戻した値で進む。
		/// 画面が自分の文で知らせたいときは、その欄の InputReverted イベントで Handled を true にする（ここへは届かなくなる）。
		/// </remarks>
		void ISDateInputRevertedReceiver.OnDateInputReverted(SDateBox box, SDateBoxInputRevertedEventArgs e)
		{
			// カレンダーを開くための確定では、知らせない（同じ場所にカレンダーが開いて重なる。日付は、そのままカレンダーで選べる）
			if (e.OpensCalendar == true)
			{
				return;
			}

			// ツールチップは Load で作る
			if (appDateToolTip == null)
			{
				return;
			}

			appDateToolTip.Show(box, e.RevertedToEmpty == true ? AppToolTipIndex.DateUnreadableCleared : AppToolTipIndex.DateUnreadableReverted);
		}
		#endregion

		#region *** Private Method ***
		/// <summary>
		/// 親画面のDBViewから、このフォーム用の別Viewを作成します(DataTableは同じ)。
		/// 作成したViewはフォームの解放時に解放されます。
		/// </summary>
		/// <param name="src">親画面のDBView</param>
		/// <returns>作成したDBView</returns>
		protected DBView CreateChildView(DBView src)
		{
			DBView dv = new DBView(src, this.BindingContext);
			ownedViews.Add(dv);
			return dv;
		}

		/// <summary>
		/// フォームのスタイルを設定します。
		/// </summary>
		void setFormStyle()
		{
			// デザイン時に変更さるとプロパティが不正となるので。。。
			if (DesignMode == false)
			{
				// トップレベルウィンドウの指定
				this.TopLevel = isDialogForm;
			}

			if (isDialogForm == true)
			{
				this.StartPosition = FormStartPosition.Manual;
				if (DesignMode == true)
				{
					// デザインモードならダイアログフォームを表示
					this.FormBorderStyle = FormBorderStyle.FixedSingle;
				}
			}
			else
			{
				// フォーム内フォームを想定
				this.FormBorderStyle = FormBorderStyle.None;
				this.StartPosition = FormStartPosition.Manual;
			}
		}

		#endregion

		#region *** Public Method ***
		/// <summary>
		/// MaxWindowTrackSizeに関わらず、指定の高さでフォームを描画します。
		/// </summary>
		/// <param name="height">高さ</param>
		public void SetHeightUnlimited(int height)
		{
			Rectangle rec = new Rectangle(
									this.Left,
									this.Top,
									this.Width,
									height);

			SetBoundsUnlimited(rec);
		}

		/// <summary>
		/// MaxWindowTrackSizeに関わらず、指定の幅でフォームを描画します。
		/// </summary>
		/// <param name="width">幅</param>
		public void SetWidthUnlimited(int width)
		{
			Rectangle rec = new Rectangle(
									this.Left,
									this.Top,
									width,
									this.Height);

			SetBoundsUnlimited(rec);
		}

		/// <summary>
		/// MaxWindowTrackSizeに関わらず、指定の位置・サイズでフォームを描画します。
		/// </summary>
		/// <param name="rec">指定位置・サイズ</param>
		public void SetBoundsUnlimited(Rectangle rec)
		{			
			MoveWindow(
				this.Handle,
				rec.X, 
				rec.Y,
				rec.Width, 
				rec.Height, 
				true);

			this.UpdateBounds();
		}

		/// <summary>
		/// 外部からの登録処理を実行します。
		/// </summary>
		/// <returns>エラー：false</returns>
		public virtual bool SaveData()
		{
			return true;
		}
		#endregion

		/// <summary>
		/// Windowsショートカットの抑制
		/// </summary>
		protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
		{
			if (keyData == Keys.F10)
			{
				// メニューストリップが表示されている場合、F10で勝手にフォーカス移動させない。
				return true;
			}

			return base.ProcessCmdKey(ref msg, keyData);
		}
	}

	/// <summary>
	/// フォームが閉じられた時の理由
	/// </summary>
	public enum FormCloseReason
	{	
		/// <summary>
		/// なし（未初期化）
		/// </summary>
		None,
		/// <summary>
		/// 閉じる。
		/// </summary>
		Close,
		/// <summary>
		/// 登録
		/// </summary>
		Save,
		/// <summary>
		/// キャンセル
		/// </summary>
		Cancel,
		/// <summary>
		/// クローズ前になんらかのエラーが発生（2010/4/6 fj）
		/// </summary>
		Error,
		/// <summary>
		/// 実行
		/// </summary>
		Exec,
	}

}
