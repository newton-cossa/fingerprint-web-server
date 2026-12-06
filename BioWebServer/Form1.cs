using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

using SuperWebSocket;
using SuperSocket.Common;
using SuperSocket.SocketBase;
using SuperSocket.SocketBase.Config;
using SuperSocket.SocketEngine;
using SuperSocket.SocketBase.Logging;
using System.IO;
using System.Drawing.Imaging;
using Microsoft.Win32;
using System.Runtime.InteropServices;

namespace BioWebServer
{
    public partial class Form1 : Form
    {
        public const int WM_DEVICECHANGE = 0x0219;
        public const int DBT_DEVICEARRIVAL = 0x8000;
        public const int DBT_DEVICEREMOVECOMPLETE = 0x8004;
        public const int WM_SESSIONNEW = 1224; //0x0400 + 200;
        public const int WM_SESSIONCLOSE = 1225; //0x0400 + 200;

        private WebSocketServer mWebSocketServer;
        private FPMessage mFPMessage;
        private FPMMatchBuffer mFPMMatchBuffer;
        private int refsize;
        private int matsize;
        private byte[] refdata = null;
        private byte[] matdata = null;
        private byte[] tp = null;
        //private byte[] image = null;
        private Boolean isclose = false;
        private string mSessionID = "";
        private OriginPolicy mOriginPolicy = OriginPolicy.Load();

        private Boolean IsOpen = false;

        private byte[] rawimagedata = null;
        private int rawimagesize = 0;
        private byte[] wsqimagedata = null;
        private int wsqimagesize = 0;
        private byte[] isotpdata = null;
        private int isotpsize = 0;
        
        [DllImport("User32.dll", EntryPoint = "SendMessage")]
        private static extern int SendMessage(IntPtr hWnd, int msg, uint wParam, uint lParam);

        [DllImport("User32.dll", EntryPoint = "SendMessage")]
        private static extern int SendMessage(IntPtr hWnd, int msg, uint wParam, ref String lParam);

        [DllImport("User32.dll", EntryPoint = "PostMessage")]
        public static extern int PostMessage(IntPtr hWnd,int Msg,int wParam,int lParam);

        public Form1()
        {
            InitializeComponent();

            refsize = 0;
            refdata = new byte[512];
            matsize = 0;
            matdata = new byte[512];

            rawimagedata = new byte[256 * 360];
            wsqimagedata = new byte[256 * 360];
            isotpdata = new byte[378];

            tp = new byte[256];

            BuildUi();
            ApplyBrandingIcon();
            label1.Text = Branding.FooterText;
        }

        /// <summary>
        /// Tray and window icon come from Res\main.ico (embedded at build time), so an edition can
        /// change them by replacing that one file instead of editing Form1.resx.
        /// </summary>
        private void ApplyBrandingIcon()
        {
            try
            {
                byte[] ico;
                using (var s = typeof(Form1).Assembly.GetManifestResourceStream("BioWebServer.Res.main.ico"))
                {
                    if (s == null)
                        return; // keep the icon from Form1.resx
                    ico = new byte[s.Length];
                    s.Read(ico, 0, ico.Length);
                }
                using (var ms = new MemoryStream(ico))
                    notifyIcon1.Icon = new Icon(ms, SystemInformation.SmallIconSize);
                using (var ms = new MemoryStream(ico))
                    this.Icon = new Icon(ms, SystemInformation.IconSize);
            }
            catch (ArgumentException)
            {
                // not a valid icon file: keep the icon from Form1.resx
            }
        }

        private void menuStrip1_ItemClicked(object sender, ToolStripItemClickedEventArgs e)
        {

        }

        private void AppendStatus(String txt)
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action<string>(AppendStatus), txt);
                return;
            }
            // One timestamped line per message (a TextBox needs \r\n to break lines).
            if (this.textBox1.TextLength > 200000)
                this.textBox1.Text = this.textBox1.Text.Substring(100000);
            this.textBox1.AppendText(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + txt + "\r\n");
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            this.Left = Screen.GetBounds(this).Width - this.Width - 5;
            this.Top = Screen.GetBounds(this).Height - this.Height - 50;

            mFPMessage = new FPMessage();
            mFPMMatchBuffer = new FPMMatchBuffer();

            StartWebSocketServer();
            mReaderPresent = IsReaderPresent();
            //this.notifyIcon1.ShowBalloonTip(1000,"Fingerprint Web Server","Runing",ToolTipIcon.Info);

            if(fpengine.OpenDevice(0, 0, 0) == 1)
            {
                if (fpengine.LinkDevice() == 1)
                {
                    AppendStatus(L.T("LogDeviceReady"));
                    //fpengine.EnrolFpChar();
                    //timer1.Enabled = true;
                    IsOpen = true;

                    SetDefault();
                }
                else
                {
                    AppendStatus(L.T("LogLinkFail"));
                }
            }else
            {
                AppendStatus(L.T("LogOpenFail")); AppendStatus(L.T("LogOpenFailHint"));
            }

            AppendStatus(L.T("LogServerReady"));            
            StartReaderWatchdog();
            timer2.Enabled = true;

            //AppendStatus(Application.ExecutablePath);
            FirstAutoRun(true);
            CheckAutoRun(Application.ExecutablePath, true);
        }

        private void Form1_FormClosed(object sender, FormClosedEventArgs e)
        {
            //fpengine.CloseDevice();
            if (this.mTlsForwarder != null)
                this.mTlsForwarder.Dispose();
            if (this.mWebSocketServer != null)
                this.mWebSocketServer.Stop();
            if (this.mCertificate != null)
                this.mCertificate.Dispose();
        }

        // Clients connect to ws://127.0.0.1:21187/fps or wss://localhost:21188/fps
        // (SuperWebSocket accepts any path).
        public const int WebSocketPort = 21187;
        public const int SecureWebSocketPort = 21188;

        private System.Security.Cryptography.X509Certificates.X509Certificate2 mCertificate;
        private TlsForwarder mTlsForwarder;

        /// <summary>
        /// Configures the WebSocket server in code (there is no &lt;superSocket&gt; section in App.config,
        /// so BootstrapFactory cannot be used). SuperSocket serves plain ws://; wss:// is handled by
        /// TlsForwarder in front of it. Returns false if setup fails.
        /// </summary>
        private bool Setup()
        {
            var server = new WebSocketServer();
            server.NewMessageReceived += new SessionHandler<WebSocketSession, string>(mWebSocketServer_NewMessageReceived);
            server.NewSessionConnected += new SessionHandler<WebSocketSession>(mWebSocketServer_NewSessionConnected);
            server.SessionClosed += new SessionHandler<WebSocketSession, SuperSocket.SocketBase.CloseReason>(mWebSocketServer_SessionClosed);
            server.NewDataReceived += new SessionHandler<WebSocketSession, byte[]>(mWebSocketServer_NewDataReceived);

            var rootConfig = new RootConfig { DisablePerformanceDataCollector = true };
            var config = new ServerConfig
            {
                Name = "BioWebServer",
                Ip = "127.0.0.1",                 // loopback only: the browser on this PC is the only client
                Port = WebSocketPort,
                MaxConnectionNumber = 100,
                MaxRequestLength = 1024 * 1024,   // base64 templates/images exceed the 1 KB default
                ReceiveBufferSize = 64 * 1024,
                SendBufferSize = 64 * 1024
            };

            if (!server.Setup(rootConfig, config, null, null, new ConsoleLogFactory(), null, null))
                return false;

            mWebSocketServer = server;
            return true;
        }

        private void StartWebSocketServer()
        {
            try
            {
                if (!Setup())
                {
                    AppendStatus(L.T("LogWsSetupFail"));
                    return;
                }
                if (!mWebSocketServer.Start())
                {
                    AppendStatus(L.T("LogWsStartFail", WebSocketPort));
                    return;
                }
                AppendStatus(L.T("LogWsListening", "ws://127.0.0.1:" + WebSocketPort + "/fps"));
                StartSecureWebSocket();
                AppendStatus(mOriginPolicy.AllowsAny
                    ? L.T("LogOriginsAny")
                    : L.T("LogOriginsList", String.Join(" ", mOriginPolicy.Raw)));
            }
            catch (Exception ex)
            {
                AppendStatus(L.T("LogWsError", ex.Message));
            }
        }

        /// <summary>wss:// on SecureWebSocketPort, relayed to the ws:// listener. Optional: ws:// keeps working without it.</summary>
        private void StartSecureWebSocket()
        {
            mCertificate = CertificateManager.GetServerCertificate(AppendStatus);
            if (mCertificate == null)
            {
                AppendStatus(L.T("LogWssNoCert"));
                return;
            }

            var forwarder = new TlsForwarder(
                mCertificate,
                new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, SecureWebSocketPort),
                new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, WebSocketPort),
                msg => this.BeginInvoke(new Action(() => AppendStatus(msg))));
            if (forwarder.Start())
            {
                mTlsForwarder = forwarder;
                AppendStatus(L.T("LogWssListening", "wss://localhost:" + SecureWebSocketPort + "/fps"));
            }
            else
            {
                AppendStatus(L.T("LogWssPortInUse", SecureWebSocketPort));
            }
        }


        void mWebSocketServer_NewMessageReceived(WebSocketSession session, string e)
        {
            Console.WriteLine("Server Message:" + e+"  "+ session.SessionID);
            //session.Send(e);

            // Second guard: never act for a page whose origin is not allowed (see NewSessionConnected).
            if (!mOriginPolicy.IsAllowed(session.Origin))
                return;

            // "status" is answered to the asking page only and does not take over the session that
            // receives the results of a running enrol/capture (mSessionID), so pages may poll it.
            if (e.IndexOf("\"status\"", StringComparison.Ordinal) >= 0)
            {
                SendStatus(session);
                return;
            }

            mSessionID = session.SessionID;
            try
            {
                // enrol/capture run on the UI thread, where the reader is (re)opened and the SDK's
                // messages are handled (Form1.Reader.cs)
                if (e.Equals("enrol"))
                {
                    BeginInvoke((Action)(() => StartOperation(true)));
                }
                else if (e.Equals("capture"))
                {
                    BeginInvoke((Action)(() => StartOperation(false)));
                }
                else if (e.Equals("match"))
                {

                }
                else
                {
                    FPMCommand fm = jsonhelper.parse<FPMCommand>(e);
                    if (fm.cmd.Equals("match"))
                    {
                        try
                        {
                            if (fm.data1.Length > 100)
                            {
                                byte[] tp1 = Convert.FromBase64String(fm.data1);
                                tp1.CopyTo(mFPMMatchBuffer.data1buf, 0);
                                mFPMMatchBuffer.data1size = tp1.Length;
                            }
                            if (fm.data2.Length > 100)
                            {
                                byte[] tp2 = Convert.FromBase64String(fm.data2);
                                tp2.CopyTo(mFPMMatchBuffer.data2buf, 0);
                                mFPMMatchBuffer.data2size = tp2.Length;
                            }
                            int sc = fpengine.MatchTemplateOne(mFPMMatchBuffer.data2buf, mFPMMatchBuffer.data1buf, mFPMMatchBuffer.data1size);

                            SendNetMessage(fpengine.FPM_MATCH, sc, null, null, null);
                        }
                        catch (Exception ex)
                        {
                        }
                    }
                    else if (fm.cmd.Equals("setdata"))
                    {
                        try
                        {
                            if (fm.data1.Length > 100)
                            {
                                byte[] tp1 = Convert.FromBase64String(fm.data1);
                                tp1.CopyTo(mFPMMatchBuffer.data1buf, 0);
                                mFPMMatchBuffer.data1size = tp1.Length;
                            }
                            if (fm.data2.Length > 100)
                            {
                                byte[] tp2 = Convert.FromBase64String(fm.data2);
                                tp2.CopyTo(mFPMMatchBuffer.data2buf, 0);
                                mFPMMatchBuffer.data2size = tp2.Length;
                            }
                        }
                        catch (Exception ex)
                        {
                        }
                    }
                    else if (fm.cmd.Equals("enrol"))
                    {
                        BeginInvoke((Action)(() => StartOperation(true)));
                    }
                    else if (fm.cmd.Equals("capture"))
                    {
                        BeginInvoke((Action)(() => StartOperation(false)));
                    }
                    else if (fm.cmd.Equals("opendevice"))
                    {
                        // on the UI thread, like Device → Reopen device (the SDK reports to the window);
                        // an explicit request also ends an operation that is still waiting
                        BeginInvoke((Action)(() => { mBusy = false; mPendingReopen = null; ReOpenDevice("LogReopenRequested"); }));
                    }
                    else if (fm.cmd.Equals("wsqimage"))
                    {
                        fpengine.ImageToWsq(rawimagedata, 256, 288, 8, 500, 2.833755f, wsqimagedata, ref wsqimagesize);
                        byte[] wsq = new byte[wsqimagesize];
                        Array.Copy(wsqimagedata, 0, wsq, 0, wsqimagesize);
                        SendNetMessage(fpengine.FPM_WSQIMAGE, 0, null, null, wsq);
                    }
                }
            }
            catch
            {

            }       
        }

        protected void mWebSocketServer_NewDataReceived(WebSocketSession session, byte[] e)
        {            
            Console.WriteLine("Server Data:" + e + "  " + session.SessionID);
            //session.Send(e, 0, e.Length);
        }
        void mWebSocketServer_SessionClosed(WebSocketSession session, SuperSocket.SocketBase.CloseReason reason)
        {
            Console.WriteLine("{0:HH:MM:ss}  与客户端:{1}的会话被关闭 原因：{2}", DateTime.Now, session.Path, reason);
                        
            //String msg = String.Format("{0:HH:MM:ss}  与客户端:{1}的会话被关闭 原因：{2}", DateTime.Now, session.Path, reason);
            //SendMessage(this.Handle, WM_SESSIONCLOSE, 0,1);
        }

        void mWebSocketServer_NewSessionConnected(WebSocketSession session)
        {
            Console.WriteLine("{0:HH:MM:ss}  与客户端:{1}创建新会话", DateTime.Now, session.Path);

            if (!mOriginPolicy.IsAllowed(session.Origin))
            {
                string origin = session.Origin;
                Console.WriteLine("Rejected connection from origin " + origin);
                AppendStatus(L.T("LogRejected", origin));
                session.CloseWithHandshake(1008, "Origin not allowed"); // 1008 = policy violation
                return;
            }

            //String msg = String.Format("{0:HH:MM:ss}  与客户端:{1}创建新会话", DateTime.Now, session.Path);
            //SendMessage(this.Handle, WM_SESSIONNEW, 1, 1);
        }

        /// <summary>Reader status for one page: FPM_STATUS, retmsg 1 ready, 2 connected but not open, 0 not connected.</summary>
        private void SendStatus(WebSocketSession session)
        {
            var msg = new FPMessage
            {
                workmsg = fpengine.FPM_STATUS,
                retmsg = IsOpen ? 1 : mReaderPresent ? 2 : 0,
                data1 = "null", data2 = "null", image = "null",
            };
            try
            {
                if (session.Connected)
                    session.Send(jsonhelper.stringify(msg));
            }
            catch
            {
            }
        }
        private void SendNetMessage(int workmsg,int retmsg,byte[] data1,byte[] data2,byte [] image)
        {
            if (mWebSocketServer == null || mWebSocketServer.State != ServerState.Running)
                return;

            mFPMessage.workmsg = workmsg;
            mFPMessage.retmsg = retmsg;
            //mFPMessage.data1 = data1;
            //mFPMessage.data2 = data2;
            //mFPMessage.image = image;
            if (data1 != null)
                mFPMessage.data1 = Convert.ToBase64String(data1, 0, data1.Length);
            else
                mFPMessage.data1 = "null";
            if (data2 != null)
                mFPMessage.data2 = Convert.ToBase64String(data2, 0, data2.Length);
            else
                mFPMessage.data2 = "null";
            if (image != null)
                mFPMessage.image = Convert.ToBase64String(image, 0, image.Length);
            else
                mFPMessage.image = "null";
            
            String cmd="";
            try
            {
                cmd = jsonhelper.stringify(mFPMessage);
            }
            catch
            {
                cmd = "error";
            }

            //广播
            /*
            foreach (var sendSession in mWebSocketServer.GetAllSessions())
            {
                sendSession.Send(cmd);
            }
            */
            //指定 (send to the session that issued the last command)
            // GetAllSessions() returns a periodically refreshed snapshot that does not yet contain
            // a just-connected client, so look the session up in the live table instead.
            if (String.IsNullOrEmpty(mSessionID))
                return;
            var sendSession = mWebSocketServer.GetSessionByID(mSessionID);
            if (sendSession != null && sendSession.Connected)
                sendSession.Send(cmd);
        }
                        

        private void notifyIcon1_Click(object sender, EventArgs e)
        {
            if (this.Visible)
                this.Hide();
            else
                this.Show();
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!isclose)
            {
                e.Cancel = true;
                HideToTray(sender, e); // the close box hides, like the Hide button
            }            
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            int wm = fpengine.GetWorkMsg();
            int rm = fpengine.GetRetMsg();
            if (wm != 0)
                OnSdkMessage(wm); // watchdog bookkeeping (Form1.Reader.cs)
            switch (wm)
            {
                case fpengine.FPM_DEVICE:
                    //AppendStatus("Not Open Reader");
                    SendNetMessage(fpengine.FPM_DEVICE, 0, null, null, null);
                    break;
                case fpengine.FPM_PLACE:
                    //AppendStatus("Please Plase Finger");
                    SendNetMessage(fpengine.FPM_PLACE, 0, null, null, null);
                    break;
                case fpengine.FPM_LIFT:
                    //AppendStatus("Please Lift Finger");
                    SendNetMessage(fpengine.FPM_LIFT, 0, null, null, null);
                    break;
                case fpengine.FPM_ENROLL:
                    {
                        if (rm == 1)
                        {
                            //AppendStatus("Enrol Fingerprint Template Succeed");
                            fpengine.GetFpCharByEnl(refdata, ref refsize);
                            switch (fpengine.GetDataType(refdata))
                            {
                                case 1:                                    
                                    fpengine.StdToIso(2, refdata, isotpdata);
                                    SendNetMessage(fpengine.FPM_ENROLL, 1, refdata, isotpdata, null);
                                    break;
                                case 2:
                                case 3:
                                    fpengine.IsoToStd(2, refdata, tp);
                                    fpengine.StdToIso(2, tp, isotpdata);
                                    SendNetMessage(fpengine.FPM_ENROLL, 1, tp, isotpdata, null);
                                    break;
                            }
                        }
                        else
                        {
                            //AppendStatus("Enrol Fingerprint Template Fail");
                            SendNetMessage(fpengine.FPM_ENROLL, 0, null, null, null);
                        }
                        //timer1.Enabled = false;
                    }
                    break;
                case fpengine.FPM_GENCHAR:
                    {
                        if (rm == 1)
                        {
                            //AppendStatus("Capure Fingerprint Template Succeed");
                            fpengine.GetFpCharByGen(matdata, ref matsize);
                            switch (fpengine.GetDataType(matdata))
                            {
                                case 1:
                                    fpengine.StdToIso(2, matdata, isotpdata);
                                    SendNetMessage(fpengine.FPM_GENCHAR, 1, matdata, isotpdata, null);
                                    break;
                                case 2:
                                case 3:
                                    fpengine.IsoToStd(2, matdata, tp);
                                    fpengine.StdToIso(2, tp, isotpdata);
                                    SendNetMessage(fpengine.FPM_GENCHAR, 1, tp, isotpdata, null);
                                    break;
                            }                            
                        }
                        else
                        {
                            //AppendStatus("Capure Fingerprint Template Fail");
                            SendNetMessage(fpengine.FPM_GENCHAR, 0, null, null, null);
                        }
                        //timer1.Enabled = false;
                    }
                    break;
                case fpengine.FPM_NEWIMAGE:
                    {
                        //System.Drawing.Bitmap fingerbmp = new Bitmap(255, 288);
                        /*
                        Graphics g = Graphics.FromImage(fingerbmp);
                        fpengine.DrawImage(g.GetHdc(), 0, 0);
                        g.Dispose();
                        pictureBoxFinger.Image = fingerbmp;
                        */
                        System.Drawing.Bitmap fingerbmp = new Bitmap(255, 288);
                        Graphics g = Graphics.FromImage(fingerbmp);
                        fpengine.DrawImage(g.GetHdc(), 0, 0);
                        g.Dispose();

                        MemoryStream ms = new MemoryStream();
                        fingerbmp.Save(ms, ImageFormat.Png);
                        ms.Position = 0;
                        byte[] image = new byte[ms.Length];
                        ms.Read(image, 0, Convert.ToInt32(ms.Length));
                        ms.Flush();

                        SendNetMessage(fpengine.FPM_NEWIMAGE, 0, null, null, image);

                        fpengine.GetImage(rawimagedata, ref rawimagesize);
                    }
                    break;
                case fpengine.FPM_TIMEOUT:
                    {
                        SendNetMessage(fpengine.FPM_TIMEOUT, 0, null, null, null);
                        //AppendStatus("Time Out");
                    }
                    break;
            }
        }

        private void exitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ExitApp(sender, e); // asks for confirmation
            //Application.Exit();
        }

        private void timer2_Tick(object sender, EventArgs e)
        {
            timer2.Enabled= false;
            this.Hide();

            //Application.ExecutablePath
        }


        public void FirstAutoRun(bool isCurrentUser)
        {
            RegistryKey reg = null;
            try
            {
                String name = "Run";
                if (isCurrentUser)
                {
                    reg = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\FGTIT\BioWebServer\", true);
                    if (reg == null)
                        reg = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\FGTIT\BioWebServer\");
                    if (reg.GetValue(name) == null)
                    {
                        SetAutoRun(Application.ExecutablePath, true, true);
                        reg.SetValue(name, true);
                    }
                }
                else
                {
                    reg = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\FGTIT\BioWebServer\", true);
                    if (reg == null)
                        reg = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\FGTIT\BioWebServer\");
                    if (reg.GetValue(name) == null)
                    {
                        SetAutoRun(Application.ExecutablePath, true, false);
                        reg.SetValue(name, true);
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception(ex.ToString());
            }
            finally
            {
                if (reg != null)
                    reg.Close();
            }
        }

        public void CheckAutoRun(string fileName, bool isCurrentUser)
        {
            RegistryKey reg = null;
            try
            {
                if (!System.IO.File.Exists(fileName))
                    throw new Exception("Not File!");
                String name = fileName.Substring(fileName.LastIndexOf(@"\") + 1);
                if (isCurrentUser)
                {
                    reg = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
                    if (reg == null)
                        reg = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run");
                    if (reg.GetValue(name) == null)
                    {
                        autoRunToolStripMenuItem.Checked = false;
                    }
                    else
                    {
                        autoRunToolStripMenuItem.Checked = true;
                    }
                }
                else
                {
                    reg = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
                    if (reg == null)
                        reg = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run");
                    if (reg.GetValue(name) == null)
                    {
                        autoRunToolStripMenuItem.Checked = false;
                    }
                    else
                    {
                        autoRunToolStripMenuItem.Checked = true;
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception(ex.ToString());
            }
            finally
            {
                if (reg != null)
                    reg.Close();
            }
        }

        public void SetAutoRun(string fileName, bool isAutoRun,bool isCurrentUser)
        {
            RegistryKey reg = null;
            try
            {
                if (!System.IO.File.Exists(fileName))
                    throw new Exception("Not File!");
                String name = fileName.Substring(fileName.LastIndexOf(@"\") + 1);
                if (isCurrentUser)
                {
                    reg = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
                    if (reg == null)
                        reg = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run");
                    if (isAutoRun)
                    {
                        if(reg.GetValue(name)==null)
                        {
                            reg.SetValue(name, fileName);
                        }
                        else
                        {
                            if (!(reg.GetValue(name).Equals(fileName)))
                                reg.SetValue(name, fileName);
                        }                        
                    }
                    else
                    {
                        //reg.SetValue(name, false);
                        reg.DeleteValue(name);
                    }
                }
                else
                {
                    reg = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
                    if (reg == null)
                        reg = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run");
                    if (isAutoRun)
                    {
                        if (reg.GetValue(name) == null)
                        {
                            reg.SetValue(name, fileName);
                        }
                        else
                        {
                            if (!(reg.GetValue(name).Equals(fileName)))
                                reg.SetValue(name, fileName);
                        }
                    }
                    else
                    {
                        //reg.SetValue(name, false);
                        reg.DeleteValue(name);
                    }
                }                
            }
            catch (Exception ex)
            {
                throw new Exception(ex.ToString());
            }
            finally
            {
                if (reg != null)
                    reg.Close();
            }

        }

        private void reopenDeviceToolStripMenuItem_Click(object sender, EventArgs e)
        {
            mBusy = false;
            mPendingReopen = null;
            ReOpenDevice();
        }

        /// <summary>Closes and reopens the reader (UI thread). reasonKey, if given, is logged first.</summary>
        private void ReOpenDevice(string reasonKey = null, params object[] args)
        {
            if (reasonKey != null)
                AppendStatus(L.T(reasonKey, args));
            fpengine.CloseDevice();
            IsOpen = false; // until it is opened and linked again
            mLastOperation = DateTime.Now;
            if (fpengine.OpenDevice(0, 0, 0) == 1)
            {
                if (fpengine.LinkDevice() == 1)
                {
                    AppendStatus(L.T("LogDeviceReady"));
                    //fpengine.EnrolFpChar();
                    //timer1.Enabled = true;
                    IsOpen = true;
                }
                else
                {
                    AppendStatus(L.T("LogLinkFail"));
                }
            }
            else
            {
                AppendStatus(L.T("LogOpenFail")); AppendStatus(L.T("LogOpenFailHint"));
            }

            mLastReopen = DateTime.Now;
            AppendStatus(L.T("LogServerReady"));
        }

        protected override void DefWndProc(ref System.Windows.Forms.Message m)
        {
            if (OnPowerBroadcast(ref m))
            {
                base.DefWndProc(ref m); // returns TRUE (allow) for the power event
                return;
            }
            switch (m.Msg)
            {
                case WM_DEVICECHANGE:
                    {
                        // ignore the device changes that closing/opening the reader may cause itself,
                        // so a reopen cannot trigger the next one
                        if (!JustReopened())
                            timer3.Enabled = true;
                        base.DefWndProc(ref m);
                    }
                    break;
                case WM_SESSIONNEW:
                    {
                        String msg = "New Session";
                        AppendStatus(msg);
                    }                    
                    break;
                case WM_SESSIONCLOSE:
                    {
                        String msg = "Close Session";
                        AppendStatus(msg);
                    }
                    break;
                default:
                    base.DefWndProc(ref m);
                    break;
            }
        }

        private void closeDeviceToolStripMenuItem_Click(object sender, EventArgs e)
        {
            fpengine.CloseDevice();
            IsOpen = false;
            AppendStatus(L.T("LogDeviceClosed"));
        }

        private void autoRunToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (autoRunToolStripMenuItem.Checked)
            {
                SetAutoRun(Application.ExecutablePath, false, true);
                autoRunToolStripMenuItem.Checked = false;
            }
            else
            {
                SetAutoRun(Application.ExecutablePath, true, true);
                autoRunToolStripMenuItem.Checked = true;
            }
        }

        /// <summary>True if a supported reader is plugged in (USB VID/PID), whether or not it is opened.</summary>
        private static bool IsReaderPresent()
        {
            if (USB.IsUsbDevice(0x2009, 0x7638))
            {
                return true;
            }
            else if (USB.IsUsbDevice(0x2109, 0x7638))
            {
                return true;
            }
            else if (USB.IsUsbDevice(0x2109, 0x7368))
            {
                return true;
            }
            else if (USB.IsUsbDevice(0x0453, 0x9005))
            {
                return true;
            }
            else if (USB.IsUsbDevice(0x0483, 0x5720))
            {
                // FGTIT "usb module" (BR_Micro) that enumerates as a USB mass-storage CD-ROM
                return true;
            }
            return false;
        }

        private void timer3_Tick(object sender, EventArgs e)
        {
            timer3.Enabled = false;

            Boolean ishave = IsReaderPresent();
            mReaderPresent = ishave;
            bool resumed = mResumePending;
            mResumePending = false;
            if (ishave)
            {
                // Reopen even when IsOpen: Windows may have reset the reader (USB selective suspend,
                // resume from sleep) in less than this timer's 2 s, leaving the old handle invalid.
                ReopenWhenIdle(resumed ? "LogReopenResume" : "LogReopenUsb");
            }
            else
            {
                mPendingReopen = null;
                if (IsOpen)
                {
                    fpengine.CloseDevice();
                    IsOpen = false;
                    AppendStatus(L.T("LogDeviceClosed"));
                }
            }
        }

        private void SetDefault()
        {
            int imgfmt = 1;
            int tpfmt = 0;

            fpengine.GetUpConfig(ref imgfmt, ref tpfmt);
            tpfmt = 0;
            fpengine.SetUpConfig(imgfmt, tpfmt);
        }

        private void deviceImageConfigToolStripMenuItem_Click(object sender, EventArgs e)
        {
            fpengine.CloseDevice();
            IsOpen = false;
            AppendStatus(L.T("LogDeviceClosed"));

            ReOpenDevice();

            int imgfmt = 1;
            int tpfmt = 0;

            fpengine.GetUpConfig(ref imgfmt, ref tpfmt);

            Form2 form2 = new Form2();
            form2.setImageFormat(imgfmt);
            if (form2.ShowDialog(this) == DialogResult.OK)
            {
                imgfmt = form2.getImageFormat();

                tpfmt = 0;
                fpengine.SetUpConfig(imgfmt, tpfmt);
            }            
        }
    }
}

