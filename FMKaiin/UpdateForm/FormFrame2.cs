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
	/// [作成者 K.Tada] の FormFrame から、Gc 系・C1 のコントロールに向けた処理（GControlDB への書き戻し、
	/// GcFunctionKey、GcComboBoxEx・GcDateEx・C1TrueDBGrid のキーの判定）を除いたもの。
	/// 従来の画面（bk フォルダー）は、元の FormFrame を継承する。
	/// 継承する画面が上書きするメソッドの名前（FormFrame_Shown など）は、元のクラスと同じにしてある。
	/// </remarks>
	public partial class FormFrame2 : Form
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
