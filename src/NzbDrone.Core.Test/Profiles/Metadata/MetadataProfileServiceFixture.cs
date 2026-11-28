using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Profiles.Metadata;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Profiles.Metadata
{
    [TestFixture]

    public class MetadataProfileServiceFixture : CoreTest<MetadataProfileService>
    {
        [Test]
        public void init_should_add_default_profiles()
        {
            Subject.Handle(new ApplicationStartedEvent());

            Mocker.GetMock<IMetadataProfileRepository>()
                  .Verify(v => v.Insert(It.IsAny<MetadataProfile>()), Times.Exactly(2));
        }

        [Test]

        //This confirms that new profiles are added only if no other profiles exists.
        //We don't want to keep adding them back if a user deleted them on purpose.
        public void Init_should_skip_if_any_profiles_already_exist()
        {
            Mocker.GetMock<IMetadataProfileRepository>()
                  .Setup(s => s.All())
                  .Returns(Builder<MetadataProfile>.CreateListOfSize(2).Build().ToList());

            Subject.Handle(new ApplicationStartedEvent());

            Mocker.GetMock<IMetadataProfileRepository>()
                  .Verify(v => v.Insert(It.Is<MetadataProfile>(x => x.Name == "Standard")), Times.Never());
        }

        [Test]
        public void init_should_add_none_profile_if_it_doesnt_exist()
        {
            Mocker.GetMock<IMetadataProfileRepository>()
                  .Setup(s => s.All())
                  .Returns(Builder<MetadataProfile>.CreateListOfSize(2).Build().ToList());

            Subject.Handle(new ApplicationStartedEvent());

            Mocker.GetMock<IMetadataProfileRepository>()
                  .Verify(v => v.Insert(It.Is<MetadataProfile>(x => x.Name == "None")), Times.Once());
        }

        [Test]
        public void init_should_move_existing_none_profile()
        {
            var profiles = Builder<MetadataProfile>.CreateListOfSize(2)
                .TheFirst(1)
                .With(x => x.Name = MetadataProfileService.NONE_PROFILE_NAME)
                .BuildList();

            Mocker.GetMock<IMetadataProfileRepository>()
                .Setup(s => s.All())
                .Returns(profiles);

            Subject.Handle(new ApplicationStartedEvent());

            Mocker.GetMock<IMetadataProfileRepository>()
                .Verify(v => v.Update(It.Is<MetadataProfile>(x => x.Id == profiles.First().Id && x.Name == "None.1")), Times.Once());

            Mocker.GetMock<IMetadataProfileRepository>()
                  .Verify(v => v.Insert(It.Is<MetadataProfile>(x => x.Name == "None")), Times.Once());
        }

        [Test]
        public void should_not_be_able_to_edit_none_profile()
        {
            var profile = Builder<MetadataProfile>.CreateNew()
                .With(p => p.Name = MetadataProfileService.NONE_PROFILE_NAME)
                .Build();

            Assert.Throws<InvalidOperationException>(() => Subject.Update(profile));
        }

        [Test]
        public void should_not_be_able_to_delete_none_profile()
        {
            var profile = Builder<MetadataProfile>.CreateNew()
                .With(p => p.Name = MetadataProfileService.NONE_PROFILE_NAME)
                .Build();

            Mocker.GetMock<IMetadataProfileRepository>().Setup(c => c.Get(profile.Id)).Returns(profile);

            Assert.Throws<MetadataProfileInUseException>(() => Subject.Delete(profile.Id));
        }

        [Test]
        public void should_not_be_able_to_delete_profile_if_assigned_to_author()
        {
            var profile = Builder<MetadataProfile>.CreateNew()
                .With(p => p.Id = 2)
                .Build();

            var authorList = Builder<Author>.CreateListOfSize(3)
                                            .Random(1)
                                            .With(c => c.MetadataProfileId = profile.Id)
                                            .Build().ToList();

            var importLists = Builder<ImportListDefinition>.CreateListOfSize(2)
                .All()
                .With(c => c.MetadataProfileId = 1)
                .Build().ToList();

            var rootFolders = Builder<RootFolder>.CreateListOfSize(2)
                .All()
                .With(f => f.DefaultMetadataProfileId = 1)
                .BuildList();

            Mocker.GetMock<IAuthorService>().Setup(c => c.GetAllAuthors()).Returns(authorList);
            Mocker.GetMock<IImportListFactory>().Setup(c => c.All()).Returns(importLists);
            Mocker.GetMock<IRootFolderService>().Setup(c => c.All()).Returns(rootFolders);
            Mocker.GetMock<IMetadataProfileRepository>().Setup(c => c.Get(profile.Id)).Returns(profile);

            Assert.Throws<MetadataProfileInUseException>(() => Subject.Delete(profile.Id));

            Mocker.GetMock<IMetadataProfileRepository>().Verify(c => c.Delete(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_not_be_able_to_delete_profile_if_assigned_to_import_list()
        {
            var profile = Builder<MetadataProfile>.CreateNew()
                .With(p => p.Id = 2)
                .Build();

            var authorList = Builder<Author>.CreateListOfSize(3)
                .All()
                .With(c => c.MetadataProfileId = 1)
                .Build().ToList();

            var importLists = Builder<ImportListDefinition>.CreateListOfSize(2)
                .Random(1)
                .With(c => c.MetadataProfileId = profile.Id)
                .Build().ToList();

            var rootFolders = Builder<RootFolder>.CreateListOfSize(2)
                .All()
                .With(f => f.DefaultMetadataProfileId = 1)
                .BuildList();

            Mocker.GetMock<IAuthorService>().Setup(c => c.GetAllAuthors()).Returns(authorList);
            Mocker.GetMock<IImportListFactory>().Setup(c => c.All()).Returns(importLists);
            Mocker.GetMock<IRootFolderService>().Setup(c => c.All()).Returns(rootFolders);
            Mocker.GetMock<IMetadataProfileRepository>().Setup(c => c.Get(profile.Id)).Returns(profile);

            Assert.Throws<MetadataProfileInUseException>(() => Subject.Delete(profile.Id));

            Mocker.GetMock<IMetadataProfileRepository>().Verify(c => c.Delete(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_not_be_able_to_delete_profile_if_assigned_to_root_folder()
        {
            var profile = Builder<MetadataProfile>.CreateNew()
                .With(p => p.Id = 2)
                .Build();

            var authorList = Builder<Author>.CreateListOfSize(3)
                .All()
                .With(c => c.MetadataProfileId = 1)
                .Build().ToList();

            var importLists = Builder<ImportListDefinition>.CreateListOfSize(2)
                .All()
                .With(c => c.MetadataProfileId = 1)
                .Build().ToList();

            var rootFolders = Builder<RootFolder>.CreateListOfSize(2)
                .Random(1)
                .With(f => f.DefaultMetadataProfileId = profile.Id)
                .BuildList();

            Mocker.GetMock<IAuthorService>().Setup(c => c.GetAllAuthors()).Returns(authorList);
            Mocker.GetMock<IImportListFactory>().Setup(c => c.All()).Returns(importLists);
            Mocker.GetMock<IRootFolderService>().Setup(c => c.All()).Returns(rootFolders);
            Mocker.GetMock<IMetadataProfileRepository>().Setup(c => c.Get(profile.Id)).Returns(profile);

            Assert.Throws<MetadataProfileInUseException>(() => Subject.Delete(profile.Id));

            Mocker.GetMock<IMetadataProfileRepository>().Verify(c => c.Delete(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_delete_profile_if_not_assigned_to_author_import_list_or_root_folder()
        {
            var profile = Builder<MetadataProfile>.CreateNew()
                .With(p => p.Id = 1)
                .Build();

            var authorList = Builder<Author>.CreateListOfSize(3)
                                            .All()
                                            .With(c => c.MetadataProfileId = 2)
                                            .Build().ToList();

            var importLists = Builder<ImportListDefinition>.CreateListOfSize(2)
                .All()
                .With(c => c.MetadataProfileId = 2)
                .Build().ToList();

            var rootFolders = Builder<RootFolder>.CreateListOfSize(2)
                .All()
                .With(f => f.DefaultMetadataProfileId = 2)
                .BuildList();

            Mocker.GetMock<IAuthorService>().Setup(c => c.GetAllAuthors()).Returns(authorList);
            Mocker.GetMock<IImportListFactory>().Setup(c => c.All()).Returns(importLists);
            Mocker.GetMock<IRootFolderService>().Setup(c => c.All()).Returns(rootFolders);
            Mocker.GetMock<IMetadataProfileRepository>().Setup(c => c.Get(profile.Id)).Returns(profile);

            Subject.Delete(1);

            Mocker.GetMock<IMetadataProfileRepository>().Verify(c => c.Delete(1), Times.Once());
        }

        [Test]
        public void FilterBooks_should_handle_series_with_null_linkitems()
        {
            // Arrange - Create an author with series that have null LinkItems (simulating the Brandon Sanderson issue)
            var profile = Builder<MetadataProfile>.CreateNew()
                .With(p => p.Id = 1)
                .With(p => p.MinPopularity = 100)
                .Build();

            var edition = Builder<Edition>.CreateNew().Build();
            var book = Builder<Book>.CreateNew()
                .With(b => b.ForeignBookId = "123")
                .With(b => b.Title = "Test Book")
                .With(b => b.Ratings = new Ratings { Value = 4.0m, Votes = 50 })
                .With(b => b.ReleaseDate = DateTime.UtcNow.AddDays(-1))
                .With(b => b.Editions = new LazyLoaded<List<Edition>>(new List<Edition> { edition }))
                .Build();

            // Create a series with null LinkItems (the problematic case)
            var seriesWithNullLinkItems = Builder<Series>.CreateNew()
                .With(s => s.Title = "Series Without Links")
                .With(s => s.LinkItems = null) // This is the null that causes the issue
                .Build();

            // Create a series with valid LinkItems for comparison
            var validSeries = Builder<Series>.CreateNew()
                .With(s => s.Title = "Valid Series")
                .Build();

            var seriesBookLink = Builder<SeriesBookLink>.CreateNew()
                .With(l => l.Book = new LazyLoaded<Book>(book))
                .With(l => l.Series = new LazyLoaded<Series>(validSeries))
                .Build();

            validSeries.LinkItems = new LazyLoaded<List<SeriesBookLink>>(new List<SeriesBookLink> { seriesBookLink });

            var author = Builder<Author>.CreateNew()
                .With(a => a.ForeignAuthorId = "204214")
                .With(a => a.MetadataProfileId = 1)
                .With(a => a.Metadata = Builder<AuthorMetadata>.CreateNew()
                    .With(m => m.ForeignAuthorId = "204214")
                    .Build())
                .With(a => a.Series = new LazyLoaded<List<Series>>(new List<Series> { seriesWithNullLinkItems, validSeries }))
                .With(a => a.Books = new LazyLoaded<List<Book>>(new List<Book> { book }))
                .Build();

            Mocker.GetMock<IMetadataProfileRepository>()
                .Setup(s => s.Get(1))
                .Returns(profile);

            Mocker.GetMock<IAuthorService>()
                .Setup(s => s.FindById(It.IsAny<string>()))
                .Returns((Author)null);

            Mocker.GetMock<IBookService>()
                .Setup(s => s.GetBooksByAuthorMetadataId(It.IsAny<int>()))
                .Returns(new List<Book>());

            Mocker.GetMock<IEditionService>()
                .Setup(s => s.GetEditionsByAuthor(It.IsAny<int>()))
                .Returns(new List<Edition>());

            Mocker.GetMock<IMediaFileService>()
                .Setup(s => s.GetFilesByAuthor(It.IsAny<int>()))
                .Returns(new List<BookFile>());

            // Act - This should not throw a NullReferenceException
            var result = Subject.FilterBooks(author, 1);

            // Assert - Should return the filtered books without crashing
            Assert.NotNull(result);
            Assert.IsInstanceOf<List<Book>>(result);
        }

        [Test]
        public void FilterBooks_should_handle_null_series_value()
        {
            // Arrange - Create an author with null Series.Value
            var profile = Builder<MetadataProfile>.CreateNew()
                .With(p => p.Id = 1)
                .With(p => p.MinPopularity = 100)
                .Build();

            var edition2 = Builder<Edition>.CreateNew().Build();
            var book2 = Builder<Book>.CreateNew()
                .With(b => b.ForeignBookId = "123")
                .With(b => b.Title = "Test Book")
                .With(b => b.Ratings = new Ratings { Value = 4.0m, Votes = 50 })
                .With(b => b.ReleaseDate = DateTime.UtcNow.AddDays(-1))
                .With(b => b.Editions = new LazyLoaded<List<Edition>>(new List<Edition> { edition2 }))
                .Build();

            var author = Builder<Author>.CreateNew()
                .With(a => a.ForeignAuthorId = "204214")
                .With(a => a.MetadataProfileId = 1)
                .With(a => a.Metadata = Builder<AuthorMetadata>.CreateNew()
                    .With(m => m.ForeignAuthorId = "204214")
                    .Build())
                .With(a => a.Series = null) // Null Series
                .With(a => a.Books = new LazyLoaded<List<Book>>(new List<Book> { book2 }))
                .Build();

            Mocker.GetMock<IMetadataProfileRepository>()
                .Setup(s => s.Get(1))
                .Returns(profile);

            Mocker.GetMock<IAuthorService>()
                .Setup(s => s.FindById(It.IsAny<string>()))
                .Returns((Author)null);

            Mocker.GetMock<IBookService>()
                .Setup(s => s.GetBooksByAuthorMetadataId(It.IsAny<int>()))
                .Returns(new List<Book>());

            Mocker.GetMock<IEditionService>()
                .Setup(s => s.GetEditionsByAuthor(It.IsAny<int>()))
                .Returns(new List<Edition>());

            Mocker.GetMock<IMediaFileService>()
                .Setup(s => s.GetFilesByAuthor(It.IsAny<int>()))
                .Returns(new List<BookFile>());

            // Act - This should not throw a NullReferenceException
            var result = Subject.FilterBooks(author, 1);

            // Assert - Should return the filtered books without crashing
            Assert.NotNull(result);
            Assert.IsInstanceOf<List<Book>>(result);
        }

        private List<Edition> FilterEditionsByLanguage(string allowedLanguages, params string[] editionLanguages)
        {
            var profile = Builder<MetadataProfile>.CreateNew()
                .With(p => p.Id = 1)
                .With(p => p.MinPopularity = 0)
                .With(p => p.MinPages = 0)
                .With(p => p.SkipMissingDate = false)
                .With(p => p.SkipMissingIsbn = false)
                .With(p => p.SkipPartsAndSets = false)
                .With(p => p.SkipSeriesSecondary = false)
                .With(p => p.AllowedLanguages = allowedLanguages)
                .With(p => p.Ignored = new List<string>())
                .Build();

            var editions = editionLanguages
                .Select((language, i) => Builder<Edition>.CreateNew()
                    .With(e => e.ForeignEditionId = $"edition-{i}")
                    .With(e => e.Title = $"Edition {i}")
                    .With(e => e.Language = language)
                    .With(e => e.PageCount = 0)
                    .Build())
                .ToList();

            var book = Builder<Book>.CreateNew()
                .With(b => b.ForeignBookId = "123")
                .With(b => b.Title = "Test Book")
                .With(b => b.Ratings = new Ratings { Value = 4.0m, Votes = 50 })
                .With(b => b.ReleaseDate = DateTime.UtcNow.AddDays(-1))
                .With(b => b.Editions = new LazyLoaded<List<Edition>>(editions))
                .Build();

            var author = Builder<Author>.CreateNew()
                .With(a => a.ForeignAuthorId = "204214")
                .With(a => a.MetadataProfileId = 1)
                .With(a => a.Metadata = Builder<AuthorMetadata>.CreateNew()
                    .With(m => m.ForeignAuthorId = "204214")
                    .Build())
                .With(a => a.Series = null)
                .With(a => a.Books = new LazyLoaded<List<Book>>(new List<Book> { book }))
                .Build();

            Mocker.GetMock<IMetadataProfileRepository>()
                .Setup(s => s.Get(1))
                .Returns(profile);

            Mocker.GetMock<IAuthorService>()
                .Setup(s => s.FindById(It.IsAny<string>()))
                .Returns((Author)null);

            Mocker.GetMock<IMediaFileService>()
                .Setup(s => s.GetFilesByAuthor(It.IsAny<int>()))
                .Returns(new List<BookFile>());

            var result = Subject.FilterBooks(author, 1);

            return result.SelectMany(x => x.Editions.Value).ToList();
        }

        [Test]
        public void FilterBooks_should_drop_editions_whose_language_lists_alternatives()
        {
            var result = FilterEditionsByLanguage("eng,null", "English", "Dutch; Flemish", "Catalan; Valencian", null, "");

            result.Select(x => x.Title).Should().BeEquivalentTo(new[] { "Edition 0", "Edition 3", "Edition 4" });
        }

        [Test]
        public void FilterBooks_should_keep_editions_whose_language_lists_alternatives_when_allowed()
        {
            var result = FilterEditionsByLanguage("nld", "English", "Dutch; Flemish");

            result.Select(x => x.Title).Should().BeEquivalentTo(new[] { "Edition 1" });
        }

        [Test]
        public void FilterBooks_should_not_treat_unknown_language_as_no_language()
        {
            var result = FilterEditionsByLanguage("eng,null", "eng", "Not A Language");

            result.Select(x => x.Title).Should().BeEquivalentTo(new[] { "Edition 0" });
        }

        [Test]
        public void FilterBooks_should_keep_all_editions_when_no_languages_set()
        {
            var result = FilterEditionsByLanguage("", "eng", "Dutch; Flemish", "Not A Language", null);

            result.Should().HaveCount(4);
        }
    }
}
