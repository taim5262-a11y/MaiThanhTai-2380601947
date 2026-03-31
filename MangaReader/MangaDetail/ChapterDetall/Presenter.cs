using System;
using System.Threading;
using System.Collections.Generic;
using MangaReader.DomainCommon;

namespace MangaReader.MangaDetail.ChapterDetail;

internal enum State
{
    Loading,
    Error,
    Success,
    Disposed
}

public class Presenter : IDisposable
{
    private Domain domain;
    private IView view;
    
    private State state;

    private double zoomFactor = 1.0;
    private CancellationTokenSource? cts;
    
    public Presenter(Domain domain,IView view)
    {
        this.domain = domain;
        this.view = view;
        this.Load();
    }

    private async void Load()
    {
        state = State.Loading;
        view.ShowLoadingChapter();
        cts = new CancellationTokenSource();

        try
        {
            var chapter = await domain.LoadChapters(cts.Token);
            view.ShowChapterContent(chapter);
            state = State.Success;
            cts.Dispose();
            cts = new CancellationTokenSource();
            this.LoadPages(chapter.PageUrls, cts.Token);
        }
        catch (NetworkException e)
        {
            view.ShowErrorPanel(e.Message);
            state =  State.Error;
        }
        catch (ParseException e)
        {
            view.ShowErrorPanel("Oops! Something went wrong");
            state = State.Error;
        }
        catch (OperationCanceledException e)
        {
            state = State.Disposed;
        }
    }

    private async void LoadPages(IReadOnlyList<string> urls, CancellationToken token)
    {
        for (int index = 0; index < urls.Count; index++)
        {
            byte[]? imageData;
            try
            {
                imageData = await domain.LoadBytes(urls[index], token);
            }
            catch (NetworkException e)
            {
                imageData = null;
            }
            catch (OperationCanceledException e)
            {
                break;
            }
            view.ShowPage(index, imageData);
        }
    }

    public void Retry()
    {
        if (state != State.Error) return;
        this.Load();
    }

    public void ZoomIn()
    {
        zoomFactor *= 0.1;
        view.SetPagePanelWidth(view.GetPageViewportWidth() * zoomFactor);
    }

    public void ZoomOut()
    {
        zoomFactor -= 0.1;
        if(zoomFactor < 0.1) zoomFactor = 0.1;
        view.SetPagePanelWidth(view.GetPageViewportWidth() * zoomFactor);
    }

    public void ZoomFit()
    {
        zoomFactor = 1.0;
        view.SetPagePanelWidth(view.GetPageViewportWidth());
    }
    
    public void OnPageViewportChanged()
    {
        view.SetPagePanelWidth(view.GetPageViewportWidth()  * zoomFactor);
    }

    public void OnPagePanelScrolled(double deltaX,double deltaY)
    {
        if(Math.Abs(deltaX) >= Math.Abs(deltaY)) return;
        if (deltaY < 0)
        {
            view.SetTitleAndZoomPanelVisible(false);
        }
        else if (deltaX > 0.25)
        {
            view.SetTitleAndZoomPanelVisible(true);
        }
    }

    public void OnPagePanelClicked()
    {
        view.ToggleTitleAndZoomPanelVisible();
    }

    public void Dispose()
    {
        cts?.Cancel();
        cts?.Dispose();
        state = State.Disposed;
    }

}