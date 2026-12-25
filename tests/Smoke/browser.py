import tempfile,base64,json,time,pathlib,requests,subprocess,websocket,os
root=pathlib.Path('artifacts').absolute()
profile_dir=tempfile.TemporaryDirectory(dir=root,ignore_cleanup_errors=True)
profile=pathlib.Path(profile_dir.name)
p=subprocess.Popen([r'C:\Program Files\Google\Chrome\Application\chrome.exe','--headless=new','--disable-gpu','--no-first-run','--no-default-browser-check','--disable-background-networking','--remote-debugging-port=0','--user-data-dir='+str(profile),'about:blank'],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,creationflags=subprocess.CREATE_NO_WINDOW)
try:
    portfile=profile/'DevToolsActivePort'
    for _ in range(100):
        try:
            port=portfile.read_text().splitlines()[0]
            tabs=requests.get('http://127.0.0.1:'+port+'/json/list',timeout=1).json()
            ws=websocket.create_connection(next(t['webSocketDebuggerUrl'] for t in tabs if t['type']=='page'),suppress_origin=True,timeout=8)
            break
        except Exception:time.sleep(.1)
    else:raise RuntimeError('Chrome startup failed')
    idx=0
    def run(method,**params):
        global idx
        idx+=1
        ws.send(json.dumps({'id':idx,'method':method,'params':params}))
        while True:
            result=json.loads(ws.recv())
            if result.get('id')==idx:
                if 'error' in result:raise ValueError(result['error'])
                return result['result']
    def js(text):
        result=run('Runtime.evaluate',expression=text,returnByValue=True)
        if 'exceptionDetails' in result:raise Exception(result['exceptionDetails']['text'])
        return result['result'].get('value')
    def snap(name,url,width,height):
        run('Emulation.setDeviceMetricsOverride',width=width,height=height,deviceScaleFactor=1,mobile=width<600)
        run('Page.navigate',url='http://127.0.0.1:'+os.getenv('PORT','5251')+url)
        for _ in range(80):
            time.sleep(.06)
            if js('document.readyState==="complete" && !!document.querySelector("main")'):break
        time.sleep(.12)
        print(name,js('[document.title, document.body.scrollWidth,innerWidth,document.querySelector(".table-responsive")?.scrollWidth,document.querySelector(".table-responsive")?.clientWidth]'))
        (root/(name+'.png')).write_bytes(base64.b64decode(run('Page.captureScreenshot',format='png')['data']))
    snap('portal','/',1440,900)
    snap('phone','/',390,844)
    js("""document.getElementById('code').value='2121000123';document.getElementById('examId').value='1';document.querySelector('form').requestSubmit()""")
    time.sleep(.45)
    assert js("!!document.querySelector('.report')")
    (root/'lookup.png').write_bytes(base64.b64decode(run('Page.captureScreenshot',format='png')['data']))
    snap('login','/Account/Login',1366,800)
    js("""document.getElementById('userName').value='tester';document.getElementById('password').value="""+json.dumps(os.environ['TESTPASS'])+""";document.querySelector('form').requestSubmit()""")
    time.sleep(.55)
    assert js("!!document.querySelector('.result-table')"),js('document.body.innerText.slice(0,150)')
    snap('desktop','/Results',1440,960)
    snap('mobile','/Results',390,844)
    snap('entry','/Results/Edit',1366,890)
    js("""document.querySelector('#student-search').value='nguyen minh anh'; document.querySelector('#student-search').dispatchEvent(new Event('input')); document.querySelector('select#ExamId').value='1';[...document.querySelectorAll('.skills input[type=number]')].forEach((el,i)=>{el.value=[4.98,7][i];el.dispatchEvent(new Event('input',{bubbles:true}))});""")
    print('Threshold',js("[document.querySelector('#StudentId').value,document.querySelector('#mean').innerText,document.querySelector('#verdict').innerText]"))
    assert js("document.querySelector('#verdict').innerText")=="Chưa đạt"
    snap('students','/Students',1280,840)
    snap('exams','/Exams',1280,840)
    snap('details','/Results/Details/1',1280,840)
    snap('report','/Home',1280,840)
    snap('new-student','/Students/Edit',1280,860)
    js("""for(const [key,v] of Object.entries({FullName:'Nguyễn Thảo Vy',Code:'SVTEST22',ClassName:'CNTT-68',BirthDate:'2003-08-10',GraduationYear:'2026'})){document.getElementById(key).value=v};document.querySelector('main form').requestSubmit()""")
    time.sleep(.65)
    assert js("document.body.innerText.includes('SVTEST22')"),js('document.body.innerText.slice(-500)')
    snap('new-result','/Results/Edit',1280,860)
    js("""document.querySelector('#StudentId').value=Array.from(document.querySelector('#StudentId').options).find(o=>o.innerText.includes('SVTEST22')).value;document.querySelector('select#ExamId').value=1;document.querySelector('#Computer').value='7.5';document.querySelector('#Speaking').value='6';document.querySelector('#Speaking').dispatchEvent(new Event('input',{bubbles:true}));document.querySelector('main form').requestSubmit()""")
    time.sleep(.6)
    assert js("document.body.innerText.includes('Đã lưu điểm')"),js('document.body.innerText.slice(-500)')
    snap('check-result','/Results?q=SVTEST22',1280,860)
    assert js("document.querySelector('tbody').innerText.includes('SVTEST22')")
    js("document.querySelector('tbody form').submit()")
    time.sleep(.5)
    snap('check-student','/Students?q=SVTEST22',1280,860)
    js("document.querySelector('tbody form').submit()")
    time.sleep(.5)
    print('Browser student + result create and delete passed')
    run('Browser.close')
finally:
    try:p.wait(timeout=3)
    except subprocess.TimeoutExpired:p.terminate()
    profile_dir.cleanup()
