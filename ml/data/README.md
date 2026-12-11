# Eğitim Verisi

Bu klasör Pima Indians Diabetes Database CSV dosyası için ayrıldı.

İndirme: https://www.kaggle.com/datasets/uciml/pima-indians-diabetes-database

`diabetes.csv` adıyla bu klasöre yerleştirin. Dosya yapısı şu şekilde olmalı (768 satır + header):

```
Pregnancies,Glucose,BloodPressure,SkinThickness,Insulin,BMI,DiabetesPedigreeFunction,Age,Outcome
6,148,72,35,0,33.6,0.627,50,1
1,85,66,29,0,26.6,0.351,31,0
...
```

`Outcome` kolonu hedef değişken: 0 = diyabet yok, 1 = diyabet var.

Dosya `.gitignore` tarafından dışlanmaz — yapay zeka eğitiminde tekrarlanabilirlik için repoda kalması bekleniyor. Boyutu küçük (~24 KB).
