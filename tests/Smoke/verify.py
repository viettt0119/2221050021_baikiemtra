import requests,subprocess,time,os,sys,uuid,io,openpyxl,sqlite3
from bs4 import BeautifulSoup
from pathlib import Path
from contextlib import closing
Path("artifacts").mkdir(exist_ok=True)
port=5251
base='http://127.0.0.1:'+str(port)
db='artifacts/test-'+uuid.uuid4().hex[:7]+'.db'
env=dict(os.environ,ASPNETCORE_URLS=base,SeedDemo='true',ConnectionStrings__HUMG='Data Source='+db,ASPNETCORE_ENVIRONMENT='Development')
log=open('artifacts/verify.log','w',encoding='utf8')
def start():
    global server
    server=subprocess.Popen(['dotnet','bin/Release/net10.0/baithi.dll'],env=env,stdout=log,stderr=log,creationflags=subprocess.CREATE_NO_WINDOW)
    for _ in range(100):
        if server.poll() is not None: raise Exception('startup failed')
        try:
            if requests.get(base,timeout=2).status_code==200:return
        except Exception:pass
        time.sleep(.1)
    raise Exception('server not ready')
def body(r):
    assert r.status_code==200,(r.url,r.status_code,r.text[:500])
    return BeautifulSoup(r.text,'html.parser')
def get(url):
    return body(s.get(base+url))
def form(url,selector='main form[method=post]'):
    f=get(url).select_one(selector)
    assert f,(url,selector)
    return f['action'],{t['name']:t.get('value','') for t in f.select('input[name]')}
def submit(f,params={},expect=302,phrase=None,files=None):
    action,vals=f
    r=s.post(base+action,data={**vals,**params},files=files,allow_redirects=False)
    page=BeautifulSoup(r.text,'html.parser')
    assert r.status_code==expect,(action,r.status_code,page.get_text(' ',strip=True)[:300])
    if phrase:assert phrase in page.get_text(' ',strip=True),(phrase,page.select('.text-danger'))
    return page
def sql(stmt):
    with closing(sqlite3.connect(db)) as conn:return conn.execute(stmt).fetchone()[0]
def lookup(code,eid,match):
    resp=submit(form('/'),dict(code=code,examId=eid),200)
    assert bool(resp.select_one('.report'))==match,(code,eid,resp.get_text(' ',strip=True)[:250])
    return resp
def delete(url,selector):
    submit(form(url,selector))
def stop():
    server.terminate()
    server.wait()
try:
    start()
    s=requests.Session()
    print('started, results',sql('select count(*) from Results'))
    assert 'Nguyễn Minh Anh' in lookup('2121000123',1,True).text
    for code,eid in [('2121000123',2),('2121',1),('2121000123',999),('2121000123',''),('212100012X',1)]:
        assert 'Nguyễn Minh Anh' not in lookup(code,eid,False).text
    for url in ['/Students','/Exams','/Results','/Results/Edit/1','/Results/Details/1','/Results/Export','/Home','/Import','/Import/Template']:
        r=s.get(base+url,allow_redirects=False)
        assert r.status_code==302 and '/Account/Login' in r.headers['Location'],(url,r.status_code)
    assert s.post(base+'/Results/Delete/1',allow_redirects=False).status_code==302
    print('public exact lookup, wrong exam/code, staff GET and POST isolation passed')
    pwd=uuid.uuid4().hex
    auth=dict(userName='tester',password=pwd)
    submit(form('/Account/Login'),dict(**auth,confirm=pwd,setup='true'))
    submit(form('/Account/Login'),dict(userName='tester',password='invalid-test'),200,'không đúng')
    submit(form('/Account/Login'),auth)
    for url in ['/Results','/Results/Edit','/Results/Edit/1','/Results/Details/1','/Students','/Students/Edit','/Exams','/Exams/Edit','/Home','/Home/Guide','/Import','/Results?status=reserve','/Results?status=expired','/Results?status=pass']:
        get(url)
    print('login failed/successful, pages, status filters OK')
    st=form('/Students/Edit')
    student=dict(Code='SV8888',FullName='Đỗ Ánh Ngọc',ClassName='CNTT-68',BirthDate='2004-02-12',GraduationYear=2026,ProgramType='Regular')
    submit(st,student)
    sid=sql("select Id from Students where Code='SV8888'")
    submit(st,student,200,'đã tồn tại')
    old=form('/Students/Edit/'+str(sid))
    submit(old,dict(ProgramType='Regular',ClassName='Lớp 68A'))
    submit(old,dict(ProgramType='Regular',ClassName='Lớp 68B'),200,'đã thay đổi')
    assert 'Lớp 68A' in get('/Students?q=do+anh+ngoc').text
    ef=form('/Exams/Edit')
    exam=dict(Name='Kỳ thi T01',Language='Tiếng Anh',ExamDate='2025-11-20',ComputerMark=5,SpeakingMark=6,Level=3)
    submit(ef,exam)
    submit(ef,exam,200,'Đã có đợt')
    eid=sql("select max(Id) from Exams")
    submit(ef,{**exam,'Name':'Kỳ thi T02','ExamDate':'2026-11-20','ComputerMark':9})
    eid2=sql("select max(Id) from Exams")
    print('student, exam CRUD and duplicate, freshness OK')
    rf=form('/Results/Edit')
    scores=dict(StudentId=sid,ExamId=eid,Computer=7,Speaking=4)
    submit(rf,{**scores,'Computer':11},200,'Nhập điểm')
    submit(rf,{**scores,'Speaking':''},200,'Nhập điểm')
    submit(rf,{**scores,'Speaking':'5.555'},200,'Nhập điểm')
    submit(rf,{**scores,'__RequestVerificationToken':''},400)
    submit(rf,{**scores,'StudentId':99999},200,'không tồn tại')
    submit(rf,scores)
    submit(rf,scores,200,'đã có điểm')
    rid=sql('select max(Id) from Results')
    edit=form('/Results/Edit/'+str(rid))
    submit(edit,{**scores,'Speaking':'4,25'})
    submit(edit,scores,200,'cửa sổ khác')
    assert 'bảo lưu' in lookup('sv8888',eid,True).text
    retake=dict(ExamId=eid2,StudentId=sid,ComputerSourceId=rid,Speaking=6)
    submit(rf,{**retake,'StudentId':2},200,'không hợp lệ')
    submit(rf,retake)
    assert 'Đạt' in lookup('SV8888',eid2,True).select_one('.outcome').text
    assert sql("select Computer from Results order by Id desc limit 1")==700
    assert 'không thể sửa' in submit(form('/Results/Edit/'+str(rid)),scores,200).text
    print('result creation, validation, edit, source reuse across attempts and rejection passed')
    data=s.get(base+'/Results/Export?q=SV8888&status=pass')
    sheet=openpyxl.load_workbook(io.BytesIO(data.content)).active
    assert sheet.max_row==2 and sheet['A2'].value=='SV8888' and sheet['L2'].value=='Đạt'
    assert len(get('/Results?pageSize=20').select('tbody tr'))==20
    print('export/pagination OK')
    if '--browser' in sys.argv:
        subprocess.run(['python','-X','utf8','tests/Smoke/browser.py'],env=dict(os.environ,TESTPASS=pwd),check=True)
    submit(form('/Results','form[action="/Account/Logout"]'))
    assert '/Account/Login' in s.get(base+'/Results').url
    stop()
    start()
    s=requests.Session()
    assert sql('select count(*) from Results')==50
    assert 'Đạt' in lookup('SV8888',eid2,True).select_one('.outcome').text
    submit(form('/Account/Login'),auth)
    print('logout, restart without duplicate seed, persisted result + login passed')
    ef=form('/Exams/Edit')
    submit(ef,{**exam,'Name':'Đợt tháng tới','ExamDate':'2029-11-01'})
    future=sql('select max(Id) from Exams')
    submit(form('/Results/Edit'),{**scores,'ExamId':future},200,'chưa diễn ra')
    assert 'đã có kết quả' in get('/Exams/Edit/'+str(eid)).text
    url='/Results?q=SV8888'
    selector=lambda ident:'form[action="/Results/Delete/'+str(ident)+'"]'
    delete(url,selector(rid))
    assert sql("select count(*) from Results")==50
    delete(url,selector(rid+1))
    delete(url,selector(rid))
    assert sql("select count(*) from Results")==48
    delete('/Students?q=SV8888','form[action="/Students/Delete/'+str(sid)+'"]')
    delete('/Exams','form[action="/Exams/Delete/'+str(eid2)+'"]')
    assert sql("select count(*) from Students")==40
    print('future exam, protection of dependent records, delete and cleanup passed')
    file=s.get(base+'/Import/Template').content
    def upload(rows):
        book=openpyxl.load_workbook(io.BytesIO(file))
        for row in rows: book.active.append(row)
        output=io.BytesIO()
        book.save(output)
        return submit(form('/Import'),dict(examId=eid),200,files={'file':('test.xlsx',output.getvalue())})
    sample=['2121000123',6,8]
    assert 'trùng mã' in upload([sample,sample]).text
    assert 'chưa có hồ sơ' in upload([sample,['ZZ1234',7,7]]).text
    assert not upload([['2121000123','=4+2',7]]).select_one('[name=token]')
    preview=upload([sample,['2121000124',1,9]])
    assert sql("select count(*) from Results")==48
    confirm=preview.select_one('form[action="/Import/Confirm"]')
    assert confirm,preview.select('.text-danger')
    payload=(confirm['action'],{i['name']:i['value'] for i in confirm.select('input[name]')})
    submit(payload)
    assert sql("select count(*) from Results")==50
    submit(payload)
    assert sql("select count(*) from Results")==50
    print('XLSX template, rejection, preview, atomic save and replay passed')
finally:
    if server.poll()==None: stop()
    log.close()
    for suffix in ('','-wal','-shm'):
        Path(db+suffix).unlink(missing_ok=True)
