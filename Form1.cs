using Microsoft.Office.Interop.Word;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using Word = Microsoft.Office.Interop.Word;

namespace OrdenamientoMultihilo
{
    public partial class Form1 : Form
    {
        private List<int> listaOriginal;
        private List<int> listaBurbuja;
        private List<int> listaQuik;
        private List<int> listaMerge;
        private List<int> listaSelection;

        private Thread hiloBurbuja;
        private Thread hiloSelection;

        private Stopwatch relojBurbuja = new Stopwatch();
        private Stopwatch relojQuik = new Stopwatch();
        private Stopwatch relojMerge = new Stopwatch();
        private Stopwatch relojSelection = new Stopwatch();

        private bool cancelarBurbuja = false;
        private bool cancelarSelection = false;
        private bool cancelarMerge = false;
        private bool cancelarQuick = false;

        private bool pausarBurbuja = false;
        private bool pausarQuicksor = false;
        private bool pausarMergesort = false;
        private bool pausarSelectionsort = false;

        private readonly object bloqueoBurbuja = new object();
        private readonly object bloqueoSelection = new object();
        private readonly object bloqueoMerge = new object();
        private readonly object bloqueoQuick = new object();


        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            try
            {
                if (chartResultados.Series.FindByName("Tiempos") == null)
                {
                    chartResultados.Series.Add("Tiempos");
                    chartResultados.Series["Tiempos"].IsValueShownAsLabel = true;
                    chartResultados.Series["Tiempos"].ChartType = SeriesChartType.Column;
                }
                backgroundWorkerQuickSort.WorkerReportsProgress = true;
                backgroundWorkerQuickSort.WorkerSupportsCancellation = true;
                
                backgroundWorker2Merge.WorkerReportsProgress = true;
                backgroundWorker2Merge.WorkerSupportsCancellation = true;
            }
            catch(Exception ex) 
            {
                MessageBox.Show("error al iniciar los tiempos");
            }
        }

        private void btnGenerar_Click(object sender, EventArgs e)
        {
            try
            {
                if(!int.TryParse(txtCantidad.Text, out int cantidad) || cantidad <= 0)
                {
                    MessageBox.Show("ingrese un numero valido de elementos");
                    return;
                }
                listaOriginal = new List<int>();
                Random rnd = new Random();

                for (int i = 0; i< cantidad; i++)
                {
                    listaOriginal.Add(rnd.Next(0, 1000));
                }
                MessageBox.Show($"cantidad generada con {cantidad} de numeros ");
            } catch (Exception ex)
            {
                MessageBox.Show("ERROR AL GENERAR LA LISTA DE LOS NUMEROS ALEATOREOS");
            }
           
        }

        private void button2_Click(object sender, EventArgs e)
        {
           if(listaOriginal == null || listaOriginal.Count == 0)
           {
                MessageBox.Show("primero genera los datos");
                return;
           }
           
           listaBurbuja = new List<int>(listaOriginal);
           listaQuik = new List<int>(listaOriginal);
           listaMerge = new List<int>(listaOriginal);
           listaSelection = new List<int>(listaOriginal);

            cancelarBurbuja = false;
            cancelarSelection = false;

            button2.Enabled = false;

            //burbuja
            try
            {
                hiloBurbuja = new Thread(OrdenarBurbuja);
                hiloBurbuja.Start();
            }
            catch (Exception ex) 
            {
                MessageBox.Show("ERROR AL INICIAR EL ALGORITMO DE BURBUJA");
            }

            // QuickSort
            try
            {
                if (!backgroundWorkerQuickSort.IsBusy)
                {
                    backgroundWorkerQuickSort.RunWorkerAsync(listaQuik);
                }

            }catch(Exception ex)
            {
                MessageBox.Show("ERROR AL INICIAR EL ALGORITMO DE QUICKSORT");
            }

            // MergeSort
            try
            {
                if (!backgroundWorker2Merge.IsBusy)
                {
                    backgroundWorker2Merge.RunWorkerAsync(listaMerge);
                }
            }catch( Exception ex)
            {
                MessageBox.Show("ERROR AL INICAR EL ALGORITMO DE MERGESORT");
            }

            // SelectionSort
            try
            {
                hiloSelection = new Thread(OrdenarSelection);
                hiloSelection.Start();
            } catch( Exception ex)
            {
                MessageBox.Show("ERROR AL COMENZAR EL ALGORITMO DE SELECTIO SORT");
            }
        }




        // ALGORITMO DE  BURBUJA
        private void OrdenarBurbuja()
        {
            try
            {
                relojBurbuja.Restart();
                int n = listaBurbuja.Count;

                for (int i = 0; i < n - 1 && !cancelarBurbuja; i++)
                {
                    for (int j = 0; j < n - i - 1 && !cancelarBurbuja; j++)
                    {
                        EsperarSiPausado(ref pausarBurbuja, bloqueoBurbuja);
                        if (listaBurbuja[j] > listaBurbuja[j + 1])
                        {
                            int temp = listaBurbuja[j];
                            listaBurbuja[j] = listaBurbuja[j + 1];
                            listaBurbuja[j + 1] = temp;
                        }
                    }

                    if (i % 500 == 0)
                    {
                        int progreso = (int)((i / (float)n) * 100);
                        this.Invoke(new Action(() =>
                        {
                            if (!this.IsDisposed)
                            {
                                progressBurbuja.Value = Math.Min(progreso, 100);
                                lblBurbuja.Text = $"Burbuja: {progreso}%";
                            }
                        }));

                    }
                }

                relojBurbuja.Stop();

                if (!cancelarBurbuja)
                {
                    this.Invoke(new Action(() =>
                    {
                        progressBurbuja.Value = 100;
                        lblBurbuja.Text = $"Burbuja: Completado en {relojBurbuja.ElapsedMilliseconds} ms";
                        AgregarResultado("Burbuja", relojBurbuja.ElapsedMilliseconds);
                        button2.Enabled = true;

                        GenerarReporteEnWord("Burbuja", relojBurbuja.ElapsedMilliseconds, listaBurbuja, listaOriginal);

                    }));
                }
            }
            catch (Exception ex)
            {
                this.Invoke(new Action(() =>
                {
                    MessageBox.Show("Error en hilo Burbuja: " + ex.Message);
                }));
            }   
        }

            

        // ALGORITMO QUICK SORT
        private void QuickSort(List<int> lista, int izquierda, int derecha, BackgroundWorker worker)
        {
            EsperarSiPausado(ref pausarQuicksor, bloqueoQuick);
            if (worker.CancellationPending)
                return;

            if (izquierda < derecha)
            {
                int pivot = Particionar(lista, izquierda, derecha);
                QuickSort(lista, izquierda, pivot - 1, worker);
                QuickSort(lista, pivot + 1, derecha, worker);
            }

            if (derecha % 1000 == 0)
            {
                int progreso = (int)((derecha / (float)lista.Count) * 100);
                worker.ReportProgress(Math.Min(progreso, 100));
                
            }
            

        }


        private int Particionar(List<int> lista, int izquierda, int derecha)
        {
            int pivote = lista[derecha];
            int i = izquierda - 1;

            for (int j = izquierda; j < derecha; j++)
            {
                if (lista[j] <= pivote)
                {
                    i++;
                    int temp = lista[i];
                    lista[i] = lista[j];
                    lista[j] = temp;
                }
            }
            int temp2 = lista[i + 1];
            lista[i + 1] = lista[derecha];
            lista[derecha] = temp2;
            return i + 1;
        }
        
        private void backgroundWorkerQuickSort_DoWork(object sender, DoWorkEventArgs e)
        {
            try
            {
                relojQuik.Restart();
                List<int> lista = (List<int>)e.Argument;
                QuickSort(lista, 0, lista.Count - 1, backgroundWorkerQuickSort);
                if (backgroundWorkerQuickSort.CancellationPending)
                {
                    e.Cancel = true;
                    return;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error en QuickSort: " + ex.Message);
            }
        }

        private void backgroundWorkerQuickSort_ProgressChanged(object sender, ProgressChangedEventArgs e)
        {
            progressQuickSort.Value = e.ProgressPercentage;
            lblQuickSort.Text = $"QuickSort: {e.ProgressPercentage}%";
        }

        private void backgroundWorkerQuickSort_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            relojQuik.Stop();
            lblQuickSort.Text = $"QuickSort: Completado en {relojQuik.ElapsedMilliseconds} ms";
            progressQuickSort.Value = 100;
            AgregarResultado("QuickSort", relojQuik.ElapsedMilliseconds);
            button2.Enabled = true;


            GenerarReporteEnWord("QuickSort", relojQuik.ElapsedMilliseconds, listaQuik, listaOriginal);

        }




        // ALGORITMO DE SELECTION SORT

        private void OrdenarSelection()
        {
            try
            {
                relojSelection.Restart();
                int n = listaSelection.Count;
                for (int i = 0; i < n - 1 && !cancelarSelection; i++)
                {
                    EsperarSiPausado(ref pausarSelectionsort, bloqueoSelection);
                    int minIndex = i;
                    for (int j = i + 1; j < n && !cancelarSelection; j++)
                    {
                        EsperarSiPausado(ref pausarSelectionsort, bloqueoSelection);
                        if (listaSelection[j] < listaSelection[minIndex])
                            minIndex = j;
                    }

                    int temp = listaSelection[minIndex];
                    listaSelection[minIndex] = listaSelection[i];
                    listaSelection[i] = temp;

                    if (i % 500 == 0)
                    {
                        int progreso = (int)((i / (float)n) * 100);
                        this.Invoke(new Action(() =>
                        {
                            if (!this.IsDisposed)
                            {
                               progressSelectionSort.Value = Math.Min(progreso, 100);
                                lblSelectionSort.Text = $"SelectionSort: {progreso}%";
                            }
                        }));
                        
                    }
                }

                relojSelection.Stop();

                if (!cancelarSelection)
                {
                    this.Invoke(new Action(() =>
                    {
                        progressSelectionSort.Value = 100;
                        lblSelectionSort.Text = $"SelectionSort: Completado en {relojSelection.ElapsedMilliseconds} ms";
                        AgregarResultado("SelectionSort", relojSelection.ElapsedMilliseconds);
                        button2.Enabled = true;

                        GenerarReporteEnWord("SelectionSort", relojSelection.ElapsedMilliseconds, listaSelection, listaOriginal);

                    }));
                }
            } catch (Exception ex)
            {
                this.Invoke(new Action(() =>
                {
                    MessageBox.Show("Error en hilo SelectionSort: " + ex.Message);
                }));
            }
        }




        private void backgroundWorker2Merge_DoWork(object sender, DoWorkEventArgs e)
        {
            try
            {
                relojMerge.Restart();
                List<int> lista = (List<int>)e.Argument;
                MergeSort(lista, 0, lista.Count - 1, backgroundWorker2Merge);
                if (backgroundWorker2Merge.CancellationPending || cancelarMerge)
                    return;

            } catch (Exception ex)
            {
                MessageBox.Show("Error en MergeSort: " + ex.Message);
            }
        }

        private void MergeSort(List<int> lista, int izquierda, int derecha, BackgroundWorker worker)
        {
            EsperarSiPausado(ref pausarMergesort, bloqueoMerge);
            if (worker.CancellationPending)
                return;

            if (izquierda < derecha)
            {
                int medio = (izquierda + derecha) / 2;
                MergeSort(lista, izquierda, medio, worker);
                MergeSort(lista, medio + 1, derecha, worker);
                Merge(lista, izquierda, medio, derecha);
                
            }
            this.Invoke(new Action(() =>
            {
               
            }));

        }

        private void Merge(List<int> lista, int izquierda, int medio, int derecha)
        {
            int n1 = medio - izquierda + 1;
            int n2 = derecha - medio;
            int[] L = new int[n1];
            int[] R = new int[n2];

            for (int i = 0; i < n1; i++)
                L[i] = lista[izquierda + i];
            for (int j = 0; j < n2; j++)
                R[j] = lista[medio + 1 + j];

            int k = izquierda, a = 0, b = 0;
            while (a < n1 && b < n2)
            {
                EsperarSiPausado(ref pausarMergesort, bloqueoMerge);
                if (L[a] <= R[b])
                    lista[k++] = L[a++];
                else
                    lista[k++] = R[b++];
            }

            while (a < n1)
                lista[k++] = L[a++];
            while (b < n2)
                lista[k++] = R[b++];
        }

        private void backgroundWorker2Merge_ProgressChanged(object sender, ProgressChangedEventArgs e)
        {
           
        }

        private void backgroundWorker2Merge_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            relojMerge.Stop();
            lblMergeSort.Text = $"MergeSort: Completado en {relojMerge.ElapsedMilliseconds} ms";
            progressMergeSort.Value = 100;
            AgregarResultado("MergeSort", relojMerge.ElapsedMilliseconds);
            button2.Enabled = true;

            GenerarReporteEnWord("MergeSort", relojMerge.ElapsedMilliseconds, listaMerge, listaOriginal);

        }


        private void btnDetener_Click(object sender, EventArgs e)
        {
            pausarBurbuja = true;
            pausarQuicksor = true;
            pausarMergesort = true;
            pausarSelectionsort = true;

            MessageBox.Show("Ejecución pausada. Usa 'Reanudar' para continuar.");
        }
        private void chartResultados_Click(object sender, EventArgs e)
        {
        }

        private void AgregarResultado(string algoritmo, long tiempoMs)
        {
            if (chartResultados.Series["Tiempos"] == null)
                chartResultados.Series.Add("Tiempos");

            chartResultados.Series["Tiempos"].Points.AddXY(algoritmo, tiempoMs);
        }

        private void limpiar_datos()
        {
            listaOriginal = null;
            listaBurbuja = null;
            listaQuik = null;
            listaMerge = null;
            listaSelection = null;

            lblBurbuja.Text = "Burbuja: ";
            lblQuickSort.Text = "QuickSort: ";
            lblMergeSort.Text = "MergeSort: ";
            lblSelectionSort.Text = "SelectionSort: ";

            progressBurbuja.Value = 0;
            progressQuickSort.Value = 0;
            progressMergeSort.Value = 0;
            progressSelectionSort.Value = 0;

            if (chartResultados.Series.FindByName("Tiempos") != null)
                chartResultados.Series["Tiempos"].Points.Clear();

            txtCantidad.Clear(); listaOriginal = null;
            listaBurbuja = null;
            listaQuik = null;
            listaMerge = null;
            listaSelection = null;

            lblBurbuja.Text = "Burbuja: ";
            lblQuickSort.Text = "QuickSort: ";
            lblMergeSort.Text = "MergeSort: ";
            lblSelectionSort.Text = "SelectionSort: ";

            progressBurbuja.Value = 0;
            progressQuickSort.Value = 0;
            progressMergeSort.Value = 0;
            progressSelectionSort.Value = 0;

            if (chartResultados.Series.FindByName("Tiempos") != null)
                chartResultados.Series["Tiempos"].Points.Clear();

            txtCantidad.Clear();
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            limpiar_datos();
            MessageBox.Show("Datos limpiados correctamente.");
        }

        private string Preview(List<int> lista)
        {
            if (lista == null || lista.Count == 0)
                return "Lista vacía";
            return string.Join(", ", lista.Take(20)) + (lista.Count > 20 ? ", ..." : "");
        }
        private void GenerarReporteEnWord(string nombreAlgoritmo, long tiempoMs, List<int> listaOrdenada, List<int> listaOriginal)
        {
            object missing = Type.Missing;
            Word.Application wordApp = null;
            Word.Document wordDoc = null;

            try
            {
                wordApp = new Word.Application();
                wordApp.Visible = false;
                wordDoc = wordApp.Documents.Add(ref missing, ref missing, ref missing, ref missing);

                // Título
                Word.Paragraph titulo = wordDoc.Content.Paragraphs.Add(ref missing);
                titulo.Range.Text = $"Reporte de Ordenamiento: {nombreAlgoritmo}";
                titulo.Range.Font.Bold = 1;
                titulo.Range.Font.Size = 16;
                titulo.Range.ParagraphFormat.Alignment = Word.WdParagraphAlignment.wdAlignParagraphCenter;
                titulo.Range.InsertParagraphAfter();

                // Información de la ejecución
                Word.Paragraph info = wordDoc.Content.Paragraphs.Add(ref missing);
                info.Range.Text = $"Algoritmo: {nombreAlgoritmo}";
                info.Range.Font.Bold = 1;
                info.Range.InsertParagraphAfter();
                info.Range.Text = $"Tiempo de ejecución: {tiempoMs} ms";
                info.Range.InsertParagraphAfter();
                info.Range.Text = $"Fecha: {DateTime.Now}";
                info.Range.InsertParagraphAfter();

                // Lista Original
                Word.Paragraph original = wordDoc.Content.Paragraphs.Add(ref missing);
                original.Range.Text = "Lista Original (primeros 20 elementos):";
                original.Range.Font.Bold = 1;
                original.Range.InsertParagraphAfter();
                original.Range.Text = Preview(listaOriginal);
                original.Range.Font.Bold = 0;
                original.Range.InsertParagraphAfter();

                // Lista Ordenada
                Word.Paragraph ordenada = wordDoc.Content.Paragraphs.Add(ref missing);
                ordenada.Range.Text = "Lista Ordenada (primeros 20 elementos):";
                ordenada.Range.Font.Bold = 1;
                ordenada.Range.InsertParagraphAfter();
                ordenada.Range.Text = Preview(listaOrdenada);
                ordenada.Range.Font.Bold = 0;
                ordenada.Range.InsertParagraphAfter();

                // Guardar el documento
                string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                string fileName = $"Reporte_{nombreAlgoritmo}_{DateTime.Now:yyyyMMdd_HHmmss}.docx";
                object filePath = System.IO.Path.Combine(desktopPath, fileName);
                wordDoc.SaveAs2(ref filePath);

                MessageBox.Show($"Reporte para {nombreAlgoritmo} guardado en {filePath}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al generar el reporte de Word para {nombreAlgoritmo}: {ex.Message}");
            }
            finally
            {
                if (wordDoc != null)
                {
                    wordDoc.Close(ref missing, ref missing, ref missing);
                    System.Runtime.InteropServices.Marshal.ReleaseComObject(wordDoc);
                }
                if (wordApp != null)
                {
                    wordApp.Quit(ref missing, ref missing, ref missing);
                    System.Runtime.InteropServices.Marshal.ReleaseComObject(wordApp);
                }
            }
        }

      
        private void toolStripMenuItem1_Click(object sender, EventArgs e) => btnGenerar.PerformClick();
        private void toolStripMenuItem2_Click(object sender, EventArgs e) => button2.PerformClick();
        private void toolStripMenuItem3_Click(object sender, EventArgs e) => btnDetener.PerformClick();
        private void toolStripMenuItem4_Click(object sender, EventArgs e) => btnClear.PerformClick();

        private void progressSelectionSort_Click(object sender, EventArgs e)
        {

        }

        private void btnReanudar_Click(object sender, EventArgs e)
        {
            ReanudarHilo(ref pausarBurbuja, bloqueoBurbuja);
            ReanudarHilo(ref pausarQuicksor, bloqueoQuick);
            ReanudarHilo(ref pausarMergesort, bloqueoMerge);
            ReanudarHilo(ref pausarSelectionsort, bloqueoSelection);

            MessageBox.Show("Ejecución reanudada.");
        }
        private void EsperarSiPausado(ref bool pausaFlag, object bloqueo)
        {
            lock (bloqueo)
            {
                while (pausaFlag)
                {
                    Monitor.Wait(bloqueo); 
                }
            }
        }

        private void ReanudarHilo(ref bool pausaFlag, object bloqueo)
        {
            lock (bloqueo)
            {
                pausaFlag = false;
                Monitor.PulseAll(bloqueo); 
            }
        }

    }
}
